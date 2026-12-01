
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyChase : MonoBehaviour
{
    [Header("Player")]
    public Transform player;

    [Header("Detection")]
    public float detectionRange = 5f;
    public float loseRange = 8f;
    public float moveSpeed = 2f;
    public float returnSpeed = 2f;
    public float stopDistance = 0.8f;

    [Header("Attack")]
    public float damage = 10f;
    public float attackRange = 1.1f;
    public float attackCooldown = 1f;
    public string damageMethod = "TakeDamage";
    public string attackTrigger = "attack";

    [Header("Anti-Abuse")]
    public float maxPathLength = 15f;
    public float giveUpTime = 1f;
    public float reaggroCooldown = 1.5f;

    [Header("Sound Effects")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip detectionSFX;
    [SerializeField] private AudioClip attackSFX;
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 1f;

    private bool playerVisibleLastFrame;

    [Header("Pathfinding")]
    public LayerMask obstacleMask;
    public float nodeSize = 0.4f;
    public float agentRadius = 0.25f;
    public float repathInterval = 0.2f;
    public int maxNodes = 4000;

    [Header("Stuck Recovery")]
    public float stuckRepathTime = 0.45f;
    public float minimumMovement = 0.015f;

    [Header("Rotation")]
    public float angleOffset = 0f;
    public float rotateSpeed = 360f;

    private Rigidbody2D rb;
    private Animator anim;

    private Vector2 startPos;

    private bool chasing;
    private bool returning;

    private List<Vector2> path = new List<Vector2>();

    private float repathTimer;
    private float noPathTimer;
    private float attackTimer;
    private float reaggroTimer;
    private float stuckTimer;

    private float requestedSpeed;
    private bool movementRequested;

    private Vector2 lastPosition;

    private Dictionary<Vector2Int, bool> walkCache =
        new Dictionary<Vector2Int, bool>();

    private ContactFilter2D filter;

    private readonly Collider2D[] overlapBuf = new Collider2D[16];
    private readonly RaycastHit2D[] castBuf = new RaycastHit2D[16];

    private class Node
    {
        public Vector2Int cell;
        public float g;
        public float f;
        public Node parent;
    }

    private static readonly Vector2Int[] dirs =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),

        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, -1)
    };

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();

        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();

        if (sfxSource == null && (detectionSFX != null || attackSFX != null))
            sfxSource = gameObject.AddComponent<AudioSource>();

        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f; // 2D sound, consistently audible.
        }

        startPos = rb.position;
        lastPosition = rb.position;

        filter = new ContactFilter2D();
        filter.useLayerMask = true;
        filter.layerMask = obstacleMask;
        filter.useTriggers = false;
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null)
                player = p.transform;
            else
                Debug.LogWarning(
                    "EnemyChase: Player not found. Check the Player tag.",
                    this
                );
        }

        if (obstacleMask.value == 0)
        {
            Debug.LogWarning(
                "EnemyChase: Obstacle Mask is empty!",
                this
            );
        }
    }

    private void Update()
    {
        if (player == null)
            return;

        movementRequested = false;
        requestedSpeed = 0f;

        float dist = Vector2.Distance(rb.position, player.position);

        // The enemy only "sees" the player when they are in range
        // and there is a clear line of sight (no obstacle in between).
        bool canSeePlayer =
            dist <= detectionRange &&
            ClearLine(rb.position, player.position);

        // Play once when sight is first gained. It can play again
        // after the enemy loses sight and sees the player later.
        if (canSeePlayer && !playerVisibleLastFrame)
            PlaySFX(detectionSFX);

        playerVisibleLastFrame = canSeePlayer;

        attackTimer -= Time.deltaTime;
        reaggroTimer -= Time.deltaTime;
        repathTimer -= Time.deltaTime;

        bool doRepath = repathTimer <= 0f;

        if (doRepath)
            repathTimer = repathInterval;

        // DETECTION

        if (!chasing && !returning &&
            reaggroTimer <= 0f &&
            doRepath &&
            canSeePlayer)
        {
            List<Vector2> newPath =
                FindPath(rb.position, player.position);

            if (newPath != null)
            {
                chasing = true;
                returning = false;
                noPathTimer = 0f;
                path = newPath;
            }
        }

        // LOSE PLAYER

        if (chasing && dist > loseRange)
        {
            chasing = false;
            returning = true;
            path.Clear();
        }

        // CHASE

        if (chasing)
        {
            if (dist <= stopDistance)
            {
                Face(player.position - transform.position);
            }
            else if (doRepath)
            {
                List<Vector2> newPath =
                    FindPath(rb.position, player.position);

                if (newPath != null)
                {
                    path = newPath;
                    noPathTimer = 0f;
                }
                else
                {
                    path.Clear();
                    noPathTimer += repathInterval;

                    if (noPathTimer >= giveUpTime)
                    {
                        chasing = false;
                        returning = true;
                        reaggroTimer = reaggroCooldown;
                    }
                }
            }

            if (chasing && dist > stopDistance)
                Follow(moveSpeed);

            // ATTACK

            if (chasing &&
                dist <= attackRange &&
                attackTimer <= 0f &&
                ClearLine(rb.position, player.position))
            {
                Attack();
            }
        }

        // RETURN TO STARTING POSITION

        else if (returning)
        {
            if (doRepath)
            {
                List<Vector2> newPath =
                    FindPath(rb.position, startPos);

                path = newPath ?? new List<Vector2> { startPos };
            }

            Follow(returnSpeed);

            if (Vector2.Distance(rb.position, startPos) < 0.1f)
            {
                rb.MovePosition(startPos);

                returning = false;
                movementRequested = false;
                path.Clear();
            }
        }

        if (anim != null)
            anim.SetBool("iswalking", movementRequested);
    }

    // PHYSICS MOVEMENT

    private void FixedUpdate()
    {
        if (!movementRequested || path.Count == 0)
        {
            lastPosition = rb.position;
            stuckTimer = 0f;
            return;
        }

        Vector2 before = rb.position;
        Vector2 waypoint = path[0];

        Vector2 nextPosition = Vector2.MoveTowards(
            before,
            waypoint,
            requestedSpeed * Time.fixedDeltaTime
        );

        rb.MovePosition(nextPosition);

        // Detect whether the enemy is physically blocked.
        float moved = Vector2.Distance(before, lastPosition);

        if (moved < minimumMovement * Time.fixedDeltaTime)
        {
            stuckTimer += Time.fixedDeltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }

        lastPosition = before;

        // If stuck, force an earlier path recalculation.
        if (stuckTimer >= stuckRepathTime)
        {
            stuckTimer = 0f;
            repathTimer = 0f;
            path.Clear();
        }

        // Remove reached waypoint.
        if (Vector2.Distance(nextPosition, waypoint) < 0.05f)
        {
            path.RemoveAt(0);
        }
    }

    // ================= ATTACK =================

    private void Attack()
    {
        attackTimer = attackCooldown;

        PlaySFX(attackSFX);

        Face(player.position - transform.position);

        if (anim != null && HasParam(attackTrigger))
            anim.SetTrigger(attackTrigger);

        player.gameObject.SendMessage(
            damageMethod,
            damage,
            SendMessageOptions.DontRequireReceiver
        );
    }

    private void PlaySFX(AudioClip clip)
    {
        if (clip == null)
            return;

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();

            if (sfxSource == null)
                sfxSource = gameObject.AddComponent<AudioSource>();

            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }

        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    private bool HasParam(string parameterName)
    {
        if (string.IsNullOrEmpty(parameterName) || anim == null)
            return false;

        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == parameterName)
                return true;
        }

        return false;
    }

    // ================= MOVEMENT =================

    private void Follow(float speed)
    {
        if (path.Count == 0)
            return;

        Vector2 direction = path[0] - rb.position;

        Face(direction);

        requestedSpeed = speed;
        movementRequested = true;
    }

    // ================= PATHFINDING =================

    private Vector2Int ToCell(Vector2 worldPosition)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPosition.x / nodeSize),
            Mathf.RoundToInt(worldPosition.y / nodeSize)
        );
    }

    private Vector2 ToWorld(Vector2Int cell)
    {
        return new Vector2(
            cell.x * nodeSize,
            cell.y * nodeSize
        );
    }

    private bool Ignored(Collider2D c)
    {
        if (c == null)
            return true;

        Transform t = c.transform;

        if (t.IsChildOf(transform))
            return true;

        if (player != null && t.IsChildOf(player))
            return true;

        return false;
    }

    private bool Walkable(Vector2Int cell)
    {
        if (walkCache.TryGetValue(cell, out bool cached))
            return cached;

        int count = Physics2D.OverlapCircle(
            ToWorld(cell),
            agentRadius,
            filter,
            overlapBuf
        );

        bool walkable = true;

        for (int i = 0; i < count; i++)
        {
            if (!Ignored(overlapBuf[i]))
            {
                walkable = false;
                break;
            }
        }

        walkCache[cell] = walkable;

        return walkable;
    }

    private bool ClearLine(Vector2 from, Vector2 to)
    {
        Vector2 direction = to - from;
        float distance = direction.magnitude;

        if (distance < 0.01f)
            return true;

        int count = Physics2D.CircleCast(
            from,
            agentRadius,
            direction / distance,
            filter,
            castBuf,
            distance
        );

        for (int i = 0; i < count; i++)
        {
            if (!Ignored(castBuf[i].collider))
                return false;
        }

        return true;
    }

    private float Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);

        return dx + dy - 0.586f * Mathf.Min(dx, dy);
    }

    private List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        if (nodeSize <= 0f)
            return null;

        walkCache.Clear();

        if (ClearLine(from, to))
            return new List<Vector2> { to };

        Vector2Int start = ToCell(from);
        Vector2Int goal = ToCell(to);

        walkCache[start] = true;

        // Find a nearby free cell if the target is inside an obstacle.
        if (!Walkable(goal))
        {
            bool found = false;

            for (int r = 1; r <= 4 && !found; r++)
            {
                for (int x = -r; x <= r && !found; x++)
                {
                    for (int y = -r; y <= r && !found; y++)
                    {
                        Vector2Int candidate =
                            new Vector2Int(goal.x + x, goal.y + y);

                        if (Walkable(candidate))
                        {
                            goal = candidate;
                            found = true;
                        }
                    }
                }
            }

            if (!found)
                return null;
        }

        Dictionary<Vector2Int, Node> all =
            new Dictionary<Vector2Int, Node>();

        HashSet<Vector2Int> closed =
            new HashSet<Vector2Int>();

        List<Node> open = new List<Node>();

        Node startNode = new Node
        {
            cell = start,
            g = 0f,
            f = Heuristic(start, goal)
        };

        all[start] = startNode;
        open.Add(startNode);

        Node end = null;
        int count = 0;

        while (open.Count > 0 && count++ < maxNodes)
        {
            int bestIndex = 0;

            for (int i = 1; i < open.Count; i++)
            {
                if (open[i].f < open[bestIndex].f)
                    bestIndex = i;
            }

            Node current = open[bestIndex];
            open.RemoveAt(bestIndex);

            if (current.cell == goal)
            {
                end = current;
                break;
            }

            closed.Add(current.cell);

            foreach (Vector2Int direction in dirs)
            {
                Vector2Int nextCell = current.cell + direction;

                if (closed.Contains(nextCell) || !Walkable(nextCell))
                    continue;

                bool diagonal =
                    direction.x != 0 && direction.y != 0;

                // Prevent diagonal movement through corners.
                if (diagonal)
                {
                    Vector2Int sideA = new Vector2Int(
                        current.cell.x + direction.x,
                        current.cell.y
                    );

                    Vector2Int sideB = new Vector2Int(
                        current.cell.x,
                        current.cell.y + direction.y
                    );

                    if (!Walkable(sideA) || !Walkable(sideB))
                        continue;
                }

                float newG = current.g +
                    (diagonal ? 1.414f : 1f);

                if (newG * nodeSize > maxPathLength)
                    continue;

                if (!all.TryGetValue(nextCell, out Node next))
                {
                    next = new Node
                    {
                        cell = nextCell,
                        g = newG,
                        f = newG + Heuristic(nextCell, goal),
                        parent = current
                    };

                    all[nextCell] = next;
                    open.Add(next);
                }
                else if (newG < next.g)
                {
                    next.g = newG;
                    next.f = newG + Heuristic(nextCell, goal);
                    next.parent = current;

                    if (!open.Contains(next))
                        open.Add(next);
                }
            }
        }

        if (end == null)
            return null;

        List<Vector2> rawPath = new List<Vector2>();

        for (Node n = end; n != null; n = n.parent)
            rawPath.Add(ToWorld(n.cell));

        rawPath.Reverse();
        rawPath.Add(to);

        // Smooth the path by skipping unnecessary waypoints.
        List<Vector2> smoothPath = new List<Vector2>();

        Vector2 currentPosition = from;
        int index = 0;

        while (index < rawPath.Count)
        {
            int furthest = index;

            for (int i = rawPath.Count - 1; i >= index; i--)
            {
                if (ClearLine(currentPosition, rawPath[i]))
                {
                    furthest = i;
                    break;
                }
            }

            smoothPath.Add(rawPath[furthest]);
            currentPosition = rawPath[furthest];
            index = furthest + 1;
        }

        return smoothPath;
    }

    // ================= ROTATION =================

    private void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return;

        float angle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg + angleOffset;

        Quaternion targetRotation =
            Quaternion.Euler(0f, 0f, angle);

        transform.rotation = rotateSpeed <= 0f
            ? targetRotation
            : Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotateSpeed * Time.deltaTime
            );
    }

    // ================= DEBUG =================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseRange);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (!Application.isPlaying || path == null)
            return;

        Gizmos.color = Color.cyan;

        Vector3 previous = transform.position;

        foreach (Vector2 waypoint in path)
        {
            Gizmos.DrawLine(previous, waypoint);
            previous = waypoint;
        }
    }

    [ContextMenu("Debug Walkable")]
    private void DebugWalkable()
    {
        if (player == null)
        {
            Debug.LogWarning("EnemyChase: No player assigned.", this);
            return;
        }

        walkCache.Clear();

        Vector2Int center = ToCell(rb.position);

        int walkableCount = 0;
        int total = 0;

        for (int x = -15; x <= 15; x++)
        {
            for (int y = -15; y <= 15; y++)
            {
                total++;

                if (Walkable(center + new Vector2Int(x, y)))
                    walkableCount++;
            }
        }

        Debug.Log(
            "Walkable: " + walkableCount + "/" + total +
            ". Path to player: " +
            (FindPath(rb.position, player.position) == null
                ? "NULL"
                : "FOUND"),
            this
        );
    }
}
