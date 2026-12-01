
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float sprintSpeed = 4.5f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float turnSpeed = 360f;

    private Rigidbody2D rb;
    private Camera cam;
    private Stamina stamina;

    private Vector2 moveInput;
    private bool sprinting;

    public static PlayerController Instance { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main;
        stamina = GetComponent<Stamina>();

        Instance = this;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (Instance == this)
            Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        cam = Camera.main;
    }

    private void Update()
    {
        if (GameState.InputLocked)
        {
            moveInput = Vector2.zero;
            sprinting = false;

            if (stamina != null)
                stamina.Tick(false);

            return;
        }

        Keyboard kb = Keyboard.current;

        if (kb == null)
            return;

        moveInput = Vector2.zero;

        if (kb.wKey.isPressed) moveInput += Vector2.up;
        if (kb.sKey.isPressed) moveInput += Vector2.down;
        if (kb.dKey.isPressed) moveInput += Vector2.right;
        if (kb.aKey.isPressed) moveInput += Vector2.left;

        moveInput = moveInput.normalized;

        bool wantsSprint =
            kb.leftShiftKey.isPressed &&
            moveInput.sqrMagnitude > 0.01f;

        // Check whether sprinting is actually allowed.
        sprinting = wantsSprint &&
                    (stamina == null || stamina.CanSprint);

        // Drain stamina only while actually sprinting.
        if (stamina != null)
            stamina.Tick(sprinting);
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        if (GameState.InputLocked)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float targetSpeed = sprinting ? sprintSpeed : walkSpeed;

        Vector2 targetVelocity = moveInput * targetSpeed;

        rb.linearVelocity = Vector2.MoveTowards(
            rb.linearVelocity,
            targetVelocity,
            acceleration * Time.fixedDeltaTime
        );

        if (cam == null)
            cam = Camera.main;

        if (cam == null || Mouse.current == null)
            return;

        Vector2 mouseWorld =
            cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        Vector2 dir = mouseWorld - rb.position;

        float targetAngle =
            Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        float newAngle = Mathf.MoveTowardsAngle(
            rb.rotation,
            targetAngle,
            turnSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(newAngle);
    }
}
