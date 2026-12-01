
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossFightMusicTrigger : MonoBehaviour
{
    [Header("Boss References")]
    [SerializeField] private EnemyHealth boss;
    [SerializeField] private BossHealthBar healthBar;

    [Header("Boss Music")]
    [SerializeField] private AudioSource musicSource;

    [Header("Settings")]
    [SerializeField] private bool playOnlyOnce = true;
    [SerializeField] private float fadeOutDuration = 2f;

    private bool encounterStarted;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;

        if (musicSource != null)
            musicSource.playOnAwake = false;
    }

    private void Start()
    {
        if (boss != null)
            boss.onDeath.AddListener(StopBossMusic);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (encounterStarted && playOnlyOnce)
            return;

        if (!IsPlayer(other))
            return;

        encounterStarted = true;

        // Show boss health bar
        if (healthBar != null && boss != null)
        {
            healthBar.Show(boss);
            Debug.Log("[BossEncounter] Boss health bar shown!");
        }
        else
        {
            Debug.LogWarning(
                "[BossEncounter] Boss or Health Bar reference missing!",
                this
            );
        }

        // Start boss music
        if (musicSource != null && musicSource.clip != null)
        {
            musicSource.volume = 1f;
            musicSource.Play();

            Debug.Log("[BossEncounter] Boss music started!");
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null)
            return true;

        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            current = current.parent;
        }

        return false;
    }

    public void StopBossMusic()
    {
        if (musicSource == null || !musicSource.isPlaying)
            return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeOutMusic());
    }

    private IEnumerator FadeOutMusic()
    {
        float originalVolume = musicSource.volume;
        float elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            musicSource.volume = Mathf.Lerp(
                originalVolume,
                0f,
                elapsed / fadeOutDuration
            );

            yield return null;
        }

        musicSource.Stop();
        musicSource.volume = originalVolume;

        fadeCoroutine = null;
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.onDeath.RemoveListener(StopBossMusic);
    }
}
