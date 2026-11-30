using UnityEngine;

public class EnemyChaseTest : MonoBehaviour
{
    public Transform player;
    public float detectionRange = 10f;
    public float moveSpeed = 2f;
    public float stopDistance = 0.8f;
    public float damage = 10f;
    public float attackRange = 1.1f;
    public float attackCooldown = 1f;
    public string damageMethod = "TakeDamage";

    Vector2 logicalPos;
    float attackTimer;
    int lastState = -1;

    void Start()
    {
        var anim = GetComponentInChildren<Animator>();
        if (anim) anim.applyRootMotion = false;

        var rb = GetComponent<Rigidbody2D>();
        if (rb) { rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0f; }

        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) player = p.transform;
        }

        logicalPos = transform.position;
        Debug.Log($"[{name}] START. player={(player ? player.name : "NULL")} rb={(rb ? rb.bodyType.ToString() : "none")} anim={(anim ? "ada" : "none")}", this);
    }

    void Update()
    {
        if (player == null) return;

        float dist = Vector2.Distance(logicalPos, player.position);
        int state = dist <= detectionRange ? 1 : 0;
        if (state != lastState)
        {
            lastState = state;
            Debug.Log($"[{name}] state={(state == 1 ? "CHASE" : "IDLE")} dist={dist:F2} detect={detectionRange}", this);
        }

        if (state == 1 && dist > stopDistance)
        {
            logicalPos = Vector2.MoveTowards(logicalPos, player.position, moveSpeed * Time.deltaTime);

            Vector2 d = (Vector2)player.position - logicalPos;
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, a);
        }

        attackTimer -= Time.deltaTime;
        if (state == 1 && dist <= attackRange && attackTimer <= 0f)
        {
            attackTimer = attackCooldown;
            player.gameObject.SendMessage(damageMethod, damage, SendMessageOptions.DontRequireReceiver);
        }
    }

    // jalan setelah Animator, jadi posisi dari script yang menang
    void LateUpdate()
    {
        transform.position = new Vector3(logicalPos.x, logicalPos.y, transform.position.z);
    }
}