    using System.Collections.Generic;
using UnityEngine;

public class EnemyChase : MonoBehaviour
{
    public Transform player;
    public float detectionRange = 5f;
    public float loseRange = 8f;
    public float moveSpeed = 2f;
    public float returnSpeed = 2f;
    public float stopDistance = 0.8f;

    [Header("Attack")]
    public float damage = 10f;
    public float attackRange = 1.1f;      // harus >= stopDistance
    public float attackCooldown = 1f;
    public string damageMethod = "TakeDamage"; // nama method di script health player
    public string attackTrigger = "attack";    // trigger Animator (opsional)

    [Header("Anti-Abuse")]
    public float maxPathLength = 15f;
    public float giveUpTime = 1f;
    public float reaggroCooldown = 1.5f;  // jeda sebelum bisa ngejar lagi setelah menyerah

    [Header("Pathfinding")]
    public LayerMask obstacleMask;        // layer dinding + props SAJA (bukan layer enemy/player)
    public float nodeSize = 0.4f;
    public float agentRadius = 0.25f;
    public float repathInterval = 0.2f;
    public int maxNodes = 4000;

    [Header("Rotasi")]
    public float angleOffset = 0f;
    public float rotateSpeed = 360f;

    Animator anim;
    Vector2 startPos;
    bool chasing, returning;
    List<Vector2> path = new List<Vector2>();
    float repathTimer, noPathTimer, attackTimer, reaggroTimer;
    Dictionary<Vector2Int, bool> walkCache = new Dictionary<Vector2Int, bool>();

    ContactFilter2D filter;
    readonly Collider2D[] overlapBuf = new Collider2D[16];
    readonly RaycastHit2D[] castBuf = new RaycastHit2D[16];

    class Node { public Vector2Int cell; public float g, f; public Node parent; }

    static readonly Vector2Int[] dirs = {
        new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1),
        new Vector2Int(1,1), new Vector2Int(1,-1), new Vector2Int(-1,1), new Vector2Int(-1,-1) };

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        startPos = transform.position;
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) player = p.transform;
            else Debug.LogWarning("EnemyChase: Player tidak ditemukan. Cek tag 'Player'.", this);
        }

        filter = new ContactFilter2D();
        filter.useLayerMask = true;
        filter.layerMask = obstacleMask;
        filter.useTriggers = false;

        if (obstacleMask.value == 0)
            Debug.LogWarning("EnemyChase: obstacleMask kosong, enemy akan tembus tembok.", this);
    }

    void Update()
    {
        if (player == null) return;

        Vector2 pos = transform.position;
        float dist = Vector2.Distance(pos, player.position);
        bool moving = false;

        attackTimer -= Time.deltaTime;
        reaggroTimer -= Time.deltaTime;
        repathTimer -= Time.deltaTime;
        bool doRepath = repathTimer <= 0f;
        if (doRepath) repathTimer = repathInterval;

        // --- deteksi: harus ada rute valid ke player ---
        if (!chasing && reaggroTimer <= 0f && doRepath && dist <= detectionRange)
        {
            var p = FindPath(pos, player.position);
            if (p != null) { chasing = true; returning = false; noPathTimer = 0f; path = p; }
        }

        if (chasing && dist > loseRange)
        {
            chasing = false; returning = true; path.Clear();
        }

        if (chasing)
        {
            if (dist <= stopDistance)
            {
                Face(player.position - transform.position);
            }
            else if (doRepath)
            {
                var p = FindPath(pos, player.position);
                if (p != null) { path = p; noPathTimer = 0f; }
                else
                {
                    path.Clear();
                    noPathTimer += repathInterval;
                    if (noPathTimer >= giveUpTime)
                    {
                        chasing = false; returning = true;
                        reaggroTimer = reaggroCooldown;
                    }
                }
            }

            if (chasing && dist > stopDistance) moving = Follow(moveSpeed);

            // --- serang ---
            if (chasing && dist <= attackRange && attackTimer <= 0f && ClearLine(pos, player.position))
                Attack();
        }
        else if (returning)
        {
            if (doRepath)
            {
                var p = FindPath(pos, startPos);
                path = p ?? new List<Vector2> { startPos };
            }
            moving = Follow(returnSpeed);

            if (Vector2.Distance(transform.position, startPos) < 0.1f)
            {
                transform.position = startPos;
                returning = false;
                moving = false;
                path.Clear();
            }
        }

        if (anim) anim.SetBool("iswalking", moving);
    }

    // ================= ATTACK =================

    void Attack()
    {
        attackTimer = attackCooldown;
        Face(player.position - transform.position);

        if (anim && HasParam(attackTrigger)) anim.SetTrigger(attackTrigger);

        // Kirim damage ke script health player (di player atau parent/child-nya)
        player.gameObject.SendMessage(damageMethod, damage, SendMessageOptions.DontRequireReceiver);
    }

    bool HasParam(string n)
    {
        if (string.IsNullOrEmpty(n)) return false;
        foreach (var p in anim.parameters) if (p.name == n) return true;
        return false;
    }

    // ================= MOVEMENT =================

    bool Follow(float speed)
    {
        if (path.Count == 0) return false;

        Vector2 pos = transform.position;
        Vector2 wp = path[0];
        Face(wp - pos);
        transform.position = Vector2.MoveTowards(pos, wp, speed * Time.deltaTime);
        if (Vector2.Distance(transform.position, wp) < 0.05f) path.RemoveAt(0);
        return true;
    }

    // ================= A* =================

    Vector2Int ToCell(Vector2 w) => new Vector2Int(Mathf.RoundToInt(w.x / nodeSize), Mathf.RoundToInt(w.y / nodeSize));
    Vector2 ToWorld(Vector2Int c) => new Vector2(c.x * nodeSize, c.y * nodeSize);

    // collider milik enemy sendiri / player tidak dianggap rintangan
    bool Ignored(Collider2D c)
    {
        if (c == null) return true;
        Transform t = c.transform;
        if (t.IsChildOf(transform)) return true;
        if (player != null && t.IsChildOf(player)) return true;
        return false;
    }

    bool Walkable(Vector2Int c)
    {
        if (walkCache.TryGetValue(c, out bool w)) return w;

        int n = Physics2D.OverlapCircle(ToWorld(c), agentRadius, filter, overlapBuf);
        w = true;
        for (int i = 0; i < n; i++)
            if (!Ignored(overlapBuf[i])) { w = false; break; }

        walkCache[c] = w;
        return w;
    }

    bool ClearLine(Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return true;

        int n = Physics2D.CircleCast(a, agentRadius, d / len, filter, castBuf, len);
        for (int i = 0; i < n; i++)
            if (!Ignored(castBuf[i].collider)) return false;
        return true;
    }

    float H(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
        return dx + dy - 0.586f * Mathf.Min(dx, dy);
    }

    // return null kalau tidak terjangkau atau terlalu jauh
    List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        if (ClearLine(from, to)) return new List<Vector2> { to };

        walkCache.Clear();
        Vector2Int start = ToCell(from), goal = ToCell(to);
        walkCache[start] = true;

        // tujuan nempel tembok -> geser ke sel bebas terdekat
        if (!Walkable(goal))
        {
            bool found = false;
            for (int r = 1; r <= 3 && !found; r++)
                for (int x = -r; x <= r && !found; x++)
                    for (int y = -r; y <= r && !found; y++)
                    {
                        var n = new Vector2Int(goal.x + x, goal.y + y);
                        if (Walkable(n)) { goal = n; found = true; }
                    }
            if (!found) return null;
        }

        var all = new Dictionary<Vector2Int, Node>();
        var closed = new HashSet<Vector2Int>();
        var open = new List<Node>();
        var s = new Node { cell = start, f = H(start, goal) };
        all[start] = s; open.Add(s);

        Node end = null;
        int count = 0;

        while (open.Count > 0 && count++ < maxNodes)
        {
            int bi = 0;
            for (int i = 1; i < open.Count; i++) if (open[i].f < open[bi].f) bi = i;
            Node cur = open[bi];
            open.RemoveAt(bi);

            if (cur.cell == goal) { end = cur; break; }
            closed.Add(cur.cell);

            foreach (var d in dirs)
            {
                var nc = cur.cell + d;
                if (closed.Contains(nc) || !Walkable(nc)) continue;

                bool diag = d.x != 0 && d.y != 0;
                if (diag && (!Walkable(new Vector2Int(cur.cell.x + d.x, cur.cell.y)) ||
                             !Walkable(new Vector2Int(cur.cell.x, cur.cell.y + d.y)))) continue;

                float ng = cur.g + (diag ? 1.414f : 1f);
                if (ng * nodeSize > maxPathLength) continue;

                if (!all.TryGetValue(nc, out Node n))
                {
                    n = new Node { cell = nc, g = ng, f = ng + H(nc, goal), parent = cur };
                    all[nc] = n; open.Add(n);
                }
                else if (ng < n.g)
                {
                    n.g = ng; n.f = ng + H(nc, goal); n.parent = cur;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
        }

        if (end == null) return null;

        var result = new List<Vector2>();
        for (Node n = end; n != null; n = n.parent) result.Add(ToWorld(n.cell));
        result.Reverse();
        result.Add(to);

        // haluskan: lompat ke waypoint terjauh yang bisa dituju lurus
        for (int j = result.Count - 1; j > 0; j--)
            if (ClearLine(from, result[j])) { result.RemoveRange(0, j); break; }

        return result;
    }

    // ================= ROTASI =================

    void Face(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        float a = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + angleOffset;
        Quaternion t = Quaternion.Euler(0, 0, a);
        transform.rotation = rotateSpeed <= 0f ? t : Quaternion.RotateTowards(transform.rotation, t, rotateSpeed * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;    Gizmos.DrawWireSphere(transform.position, loseRange);
        Gizmos.color = new Color(1f, 0.5f, 0f); Gizmos.DrawWireSphere(transform.position, attackRange);
        if (!Application.isPlaying) return;
        Gizmos.color = Color.cyan;
        Vector3 prev = transform.position;
        foreach (var p in path) { Gizmos.DrawLine(prev, p); prev = p; }
    }
    [ContextMenu("Debug Walkable")]
void DebugWalkable()
{
    var f = new ContactFilter2D { useLayerMask = true, layerMask = obstacleMask, useTriggers = false };
    var hits = new Collider2D[32];

    // 1) Apa yang nutupin posisi enemy & player?
    foreach (var pt in new[] { (Vector2)transform.position, (Vector2)player.position })
    {
        int n = Physics2D.OverlapCircle(pt, agentRadius, f, hits);
        for (int i = 0; i < n; i++)
            Debug.Log($"Blok di {pt}: {hits[i].name} (layer {LayerMask.LayerToName(hits[i].gameObject.layer)}, ignored={Ignored(hits[i])})", hits[i]);
    }

    // 2) Berapa persen sel di sekitar enemy yang dianggap walkable?
    walkCache.Clear();
    Vector2Int c = ToCell(transform.position);
    int ok = 0, total = 0;
    for (int x = -15; x <= 15; x++)
        for (int y = -15; y <= 15; y++) { total++; if (Walkable(c + new Vector2Int(x, y))) ok++; }
    Debug.Log($"Walkable {ok}/{total} sel. Path ke player: {(FindPath(transform.position, player.position) == null ? "NULL" : "ADA")}");
}
}