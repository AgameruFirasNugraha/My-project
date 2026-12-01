
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class BossHealthBar : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image fill;
    [SerializeField] private Image trail;

    [Header("Animation")]
    [SerializeField] private float fillSpeed = 3f;
    [SerializeField] private float trailDelay = 0.4f;
    [SerializeField] private float trailSpeed = 0.6f;
    [SerializeField] private float fadeSpeed = 4f;

    private CanvasGroup group;

    private EnemyHealth boss;

    private float target = 1f;
    private float trailTimer;

    private bool visible;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        visible = false;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    public void Show(EnemyHealth newBoss)
    {
        if (newBoss == null)
            return;

        Unsubscribe();

        boss = newBoss;

        boss.OnHealthChanged += OnChanged;
        boss.onDeath.AddListener(Hide);

        target = boss.Max > 0f
            ? boss.Current / boss.Max
            : 0f;

        if (fill != null)
            fill.fillAmount = target;

        if (trail != null)
            trail.fillAmount = target;

        visible = true;
    }

    public void Hide()
    {
        visible = false;
    }

    private void Unsubscribe()
    {
        if (boss == null)
            return;

        boss.OnHealthChanged -= OnChanged;
        boss.onDeath.RemoveListener(Hide);

        boss = null;
    }

    private void OnChanged(float current, float max)
    {
        target = max > 0f ? current / max : 0f;

        trailTimer = trailDelay;

        if (trail != null && trail.fillAmount < target)
            trail.fillAmount = target;
    }

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(
            group.alpha,
            visible ? 1f : 0f,
            fadeSpeed * Time.deltaTime
        );

        if (fill != null)
        {
            fill.fillAmount = Mathf.MoveTowards(
                fill.fillAmount,
                target,
                fillSpeed * Time.deltaTime
            );
        }

        if (trail != null)
        {
            trailTimer -= Time.deltaTime;

            if (trailTimer <= 0f)
            {
                trail.fillAmount = Mathf.MoveTowards(
                    trail.fillAmount,
                    target,
                    trailSpeed * Time.deltaTime
                );
            }
        }
    }
}
