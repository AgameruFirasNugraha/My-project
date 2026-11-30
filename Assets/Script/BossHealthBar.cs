using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Health bar boss: fade-in saat Show(), bar turun halus,
/// plus "trail" (bar merah di belakang yang menyusul pelan).
/// Pasang di panel UI yang punya CanvasGroup.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class BossHealthBar : MonoBehaviour
{
    [Header("Referensi UI (Image Type = Filled, Horizontal)")]
    [SerializeField] Image fill;
    [SerializeField] Image trail;            // opsional, taruh DI BELAKANG fill

    [Header("Animasi")]
    [SerializeField] float fillSpeed = 3f;   // 1 = turun penuh dalam 1 detik
    [SerializeField] float trailDelay = 0.4f;
    [SerializeField] float trailSpeed = 0.6f;
    [SerializeField] float fadeSpeed = 4f;

    CanvasGroup group;
    [Header("Boss")]
    [SerializeField] EnemyHealth boss;
    float target = 1f;
    float trailTimer;
    bool visible;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    void Start()
    {
        if (boss != null) Show(boss);
    }

    void OnDestroy()
    {
        Unsubscribe();
    }

    public void Show(EnemyHealth b)
    {
        Unsubscribe();
        boss = b;
        boss.OnHealthChanged += OnChanged;
        boss.onDeath.AddListener(Hide);

        target = boss.Max > 0f ? boss.Current / boss.Max : 0f;
        fill.fillAmount = target;
        if (trail) trail.fillAmount = target;

        visible = true;
    }

    public void Hide()
    {
        visible = false;
    }

    void Unsubscribe()
    {
        if (boss == null) return;
        boss.OnHealthChanged -= OnChanged;
        boss.onDeath.RemoveListener(Hide);
        boss = null;
    }

    void OnChanged(float current, float max)
    {
        target = max > 0f ? current / max : 0f;
        trailTimer = trailDelay;

        // kena heal: trail langsung ikut naik
        if (trail && trail.fillAmount < target) trail.fillAmount = target;
    }

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.deltaTime);

        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, fillSpeed * Time.deltaTime);

        if (trail)
        {
            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
                trail.fillAmount = Mathf.MoveTowards(trail.fillAmount, target, trailSpeed * Time.deltaTime);
        }
    }
}