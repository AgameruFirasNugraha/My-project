using System;
using UnityEngine;
using UnityEngine.Events;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 50f;
    public UnityEvent onDeath;

    public event Action<float, float> OnHealthChanged; // (current, max)
    public float Current => health;
    public float Max => maxHealth;
    public bool IsDead => dead;

    private float health;
    private bool dead;

    void Awake()
    {
        health = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (dead) { return; }

        health -= amount;
        OnHealthChanged?.Invoke(Mathf.Max(health, 0f), maxHealth);

        if (health <= 0f) { Die(); }
    }

    void Die()
    {
        dead = true;
        onDeath.Invoke();
        Destroy(gameObject);
    }
}