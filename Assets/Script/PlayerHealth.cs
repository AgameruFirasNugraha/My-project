using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private Image healthBar;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private Image damageFlash;
    [SerializeField] private float flashFadeSpeed = 2f;
    [SerializeField] private string spawnObjectName = "SpawnPlayer";

    private float health;
    private bool dead;
    private Rigidbody2D rb;
    private Vector3 respawnPoint;

    void Awake()
    {
        Time.timeScale = 1f;
        health = maxHealth;
        dead = false;

        rb = GetComponent<Rigidbody2D>();
        respawnPoint = transform.position;

        healthBar.fillAmount = 1f;
        deathPanel.SetActive(false);
        SetFlashAlpha(0f);
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GameObject spawn = GameObject.Find(spawnObjectName);
        respawnPoint = spawn != null ? spawn.transform.position : transform.position;
    }

    void Update()
    {
        if (dead && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Respawn();
        }

        if (damageFlash != null && damageFlash.color.a > 0f)
        {
            Color c = damageFlash.color;
            c.a = Mathf.MoveTowards(c.a, 0f, flashFadeSpeed * Time.unscaledDeltaTime);
            damageFlash.color = c;
        }
    }

    public void TakeDamage(float amount)
    {
        if (dead) { return; }

        health = Mathf.Max(0f, health - amount);
        healthBar.fillAmount = health / maxHealth;
        SetFlashAlpha(0.5f);

        if (health <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (dead) { return; }

        health = Mathf.Min(maxHealth, health + amount);
        healthBar.fillAmount = health / maxHealth;
    }

    void Die()
    {
        dead = true;
        deathPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    void Respawn()
    {
        dead = false;
        health = maxHealth;
        healthBar.fillAmount = 1f;
        deathPanel.SetActive(false);
        SetFlashAlpha(0f);
        Time.timeScale = 1f;

        TeleportTo(respawnPoint);
    }

    void TeleportTo(Vector3 target)
    {
        Transform parent = transform.parent;
        if (parent != null && parent.TryGetComponent(out Rigidbody2D parentRb))
        {
            parentRb.linearVelocity = Vector2.zero;
            parentRb.angularVelocity = 0f;
            parentRb.position = target;
            parent.position = target;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.position = target;
        }

        transform.position = target;
        Physics2D.SyncTransforms();
    }

    void SetFlashAlpha(float alpha)
    {
        if (damageFlash == null) { return; }

        Color c = damageFlash.color;
        c.a = alpha;
        damageFlash.color = c;
    }
}

public interface IDamageable
{
    void TakeDamage(float amount);
}
