using System.Collections;
using UnityEngine;

/// <summary>
/// Serangan gasing: enemy berhenti sebentar (windup), lalu meluncur ke arah player
/// sambil berputar. Animasi tetap idle, putaran murni dari script.
/// Taruh di objek yang sama dengan EnemyChase.
/// </summary>
[RequireComponent(typeof(EnemyChase))]
public class EnemySpinAttack : MonoBehaviour
{
    [Header("Trigger")]
    public float triggerRange = 3f;        // jarak ke player untuk mulai charge (< detectionRange)
    public float cooldown = 2.5f;          // jeda antar charge
    public bool needLineOfSight = true;    // tidak charge kalau ada tembok di antara

    [Header("Windup (telegraph)")]
    public float windupTime = 0.5f;        // diam + mulai muter pelan sebelum meluncur

    [Header("Spin Charge")]
    public float chargeDuration = 0.8f;
    [Tooltip("Pengali dari moveSpeed EnemyChase saat jadi gasing")]
    public float speedMultiplier = 3f;
    [Tooltip("Pengali speed sepanjang charge (x = 0..1 waktu, y = pengali)")]
    public AnimationCurve speedCurve = new AnimationCurve(
        new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.7f));
    public float spinSpeed = 1440f;        // derajat per detik
    public float recoveryTime = 0.5f;      // pusing sebentar setelah charge (muter melambat)

    [Header("Damage")]
    public float damage = 15f;
    public float hitRadius = 0.7f;         // jarak enemy-player yang dihitung kena
    public bool hitOncePerCharge = true;   // false = damage berulang tiap hitInterval
    public float hitInterval = 0.3f;
    public string damageMethod = "TakeDamage";

    [Header("Misc")]
    public bool disableChaseMelee = true;  // matiin serangan biasa bawaan EnemyChase

    EnemyChase chase;
    Animator anim;
    Transform player;
    bool charging;
    float cooldownTimer;

    void Awake()
    {
        chase = GetComponent<EnemyChase>();
        anim = GetComponentInChildren<Animator>();
        if (disableChaseMelee) chase.attackRange = 0f; // dist <= 0 tidak pernah true
    }

    void OnDisable()
    {
        // jaga-jaga kalau script dimatikan di tengah charge
        charging = false;
        if (chase) chase.enabled = true;
    }

    void Update()
    {
        if (charging) return;

        if (player == null) player = chase.player;
        if (player == null) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        float dist = Vector2.Distance(transform.position, player.position);
        if (dist > triggerRange) return;

        if (needLineOfSight && Physics2D.Linecast(transform.position, player.position, chase.obstacleMask))
            return;

        StartCoroutine(ChargeRoutine());
    }

    IEnumerator ChargeRoutine()
    {
        charging = true;
        chase.enabled = false;   // EnemyChase berhenti gerak/rotasi selama charge
        SetWalking(false);       // paksa animasi idle

        // ---------- WINDUP: diam, muter makin cepat ----------
        float t = 0f;
        while (t < windupTime)
        {
            t += Time.deltaTime;
            Spin(Mathf.Lerp(0f, spinSpeed * 0.5f, t / windupTime));
            SetWalking(false);
            yield return null;
        }

        // arah dikunci di akhir windup -> player bisa dodge
        Vector2 dir = (Vector2)player.position - (Vector2)transform.position;
        dir = dir.sqrMagnitude < 0.0001f ? (Vector2)transform.right : dir.normalized;

        // ---------- CHARGE: meluncur + muter + damage ----------
        t = 0f;
        float hitTimer = 0f;
        bool hasHit = false;

        while (t < chargeDuration)
        {
            float dt = Time.deltaTime;
            t += dt;

            float speed = chase.moveSpeed * speedMultiplier * speedCurve.Evaluate(t / chargeDuration);
            float step = speed * dt;

            if (Blocked(dir, step)) break; // nabrak tembok -> stop

            transform.position += (Vector3)(dir * step);
            Spin(spinSpeed);
            SetWalking(false);

            hitTimer -= dt;
            bool canHit = !(hitOncePerCharge && hasHit) && hitTimer <= 0f;
            if (canHit && Vector2.Distance(transform.position, player.position) <= hitRadius)
            {
                player.gameObject.SendMessage(damageMethod, damage, SendMessageOptions.DontRequireReceiver);
                hasHit = true;
                hitTimer = hitInterval;
            }

            yield return null;
        }

        // ---------- RECOVERY: pusing, muter melambat ----------
        t = 0f;
        while (t < recoveryTime)
        {
            t += Time.deltaTime;
            Spin(Mathf.Lerp(spinSpeed * 0.5f, 0f, t / recoveryTime));
            SetWalking(false);
            yield return null;
        }

        cooldownTimer = cooldown;
        charging = false;
        chase.enabled = true;
    }

    void Spin(float degPerSec)
    {
        transform.Rotate(0f, 0f, degPerSec * Time.deltaTime);
    }

    void SetWalking(bool v)
    {
        if (anim) anim.SetBool("iswalking", v);
    }

    bool Blocked(Vector2 dir, float step)
    {
        var hits = Physics2D.CircleCastAll(transform.position, chase.agentRadius, dir, step + 0.02f, chase.obstacleMask);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, triggerRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}