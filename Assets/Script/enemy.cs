using UnityEngine;

public class enamy : MonoBehaviour
{
    public float moveSpeed = 1f;
    Rigidbody2D rb;
    Transform target;
    Vector2 moveDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        AcquireTarget();
    }

    // Update is called once per frame
    void Update()
    {
        if (!target) { AcquireTarget(); }
        if (target)
        {
            Vector3 direction = (target.position - transform.position).normalized;
            moveDirection = direction;
        }
    }

    private void FixedUpdate()
    {
        if (target && rb)
        {
            rb.linearVelocity = new Vector2(moveDirection.x, moveDirection.y) * moveSpeed;
        }
    }

    private void AcquireTarget()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            PlayerController pc = PlayerController.Instance != null
                ? PlayerController.Instance
                : FindAnyObjectByType<PlayerController>();
            if (pc != null) { player = pc.gameObject; }
        }
        if (player != null) { target = player.transform; }
    }
}
