
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BossEndingCutscene : MonoBehaviour
{
    [Header("Boss")]
    [SerializeField] private EnemyHealth boss;

    [Header("Optional Patient Reveal")]
    [SerializeField] private SpriteRenderer bossSpriteRenderer;
    [SerializeField] private Sprite normalPatientSprite;
    [SerializeField] private float revealDuration = 0.5f;

    [Header("Voice Lines - Optional")]
    [SerializeField] private AudioClip distantDoctorLine;
    [SerializeField] private AudioClip nurseLine;
    [SerializeField] private AudioClip doctorCanYouHear;
    [SerializeField] private AudioClip doctorSafe;
    [SerializeField] private AudioClip doctorWelcomeBack;

    [Header("Audio Volume")]
    [Range(0f, 1f)]
    [SerializeField] private float voiceVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float glitchVolume = 0.7f;

    [Range(0f, 1f)]
    [SerializeField] private float heartbeatVolume = 0.8f;

    [Header("Cutscene Timing")]
    [SerializeField] private float silenceDuration = 1.5f;
    [SerializeField] private float fadeDuration = 1.2f;

    [Header("Credits")]
    [SerializeField] private float creditsScrollSpeed = 35f;
    [SerializeField] private float creditsDuration = 20f;

    [Header("Main Menu")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private float menuReturnDelay = 3f;

    [Header("Skip Button")]
    [SerializeField] private bool allowSkipping = true;
    [SerializeField] private int skipButtonWidth = 130;
    [SerializeField] private int skipButtonHeight = 45;

    [Header("Text Appearance")]
    [SerializeField] private int normalTextSize = 32;
    [SerializeField] private int titleTextSize = 54;
    [SerializeField] private int creditsTextSize = 25;

    private AudioSource voiceSource;
    private AudioSource glitchSource;
    private AudioSource heartbeatSource;

    private AudioClip generatedGlitch;
    private AudioClip generatedHeartbeat;

    private Texture2D blackTexture;

    private bool endingStarted;
    private bool skipRequested;
    private bool loadingMenu;
    private bool creditsRunning;

    private float screenAlpha;
    private float textAlpha;
    private float currentTextSize;
    private float creditsPosition;

    private string currentMessage = "";

    private GUIStyle messageStyle;
    private GUIStyle creditsStyle;
    private GUIStyle skipStyle;

    private readonly string[] credits =
    {
        "THE NIGHT SHIFT",
        "",
        "A GAME BY",
        "YOUR NAME",
        "",
        "GAME DESIGN",
        "YOUR NAME",
        "",
        "PROGRAMMING",
        "YOUR NAME",
        "",
        "ART AND ENVIRONMENT",
        "YOUR NAME",
        "",
        "SOUND DESIGN",
        "YOUR NAME",
        "",
        "SPECIAL THANKS",
        "To everyone who supported this project.",
        "",
        "THANK YOU FOR PLAYING",
        "",
        "SOMEWHERE, THE DAY BEGINS."
    };

    private void Awake()
    {
        blackTexture = new Texture2D(1, 1);
        blackTexture.SetPixel(0, 0, Color.black);
        blackTexture.Apply();

        voiceSource = CreateAudioSource();
        glitchSource = CreateAudioSource();
        heartbeatSource = CreateAudioSource();

        generatedGlitch = GenerateGlitchSound();
        generatedHeartbeat = GenerateHeartbeatSound();

        heartbeatSource.clip = generatedHeartbeat;
        heartbeatSource.loop = true;
        heartbeatSource.volume = heartbeatVolume;

        screenAlpha = 0f;
        textAlpha = 0f;
    }

    private AudioSource CreateAudioSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = false;

        return source;
    }

    private void Start()
    {
        if (boss == null)
        {
            Debug.LogError(
                "[BossEndingCutscene] Boss reference is missing!",
                this
            );

            return;
        }

        boss.onDeath.AddListener(BeginEnding);
    }

    private void BeginEnding()
    {
        if (endingStarted)
            return;

        endingStarted = true;
        StartCoroutine(PlayEnding());
    }

    private IEnumerator PlayEnding()
    {
        GameState.InputLocked = true;

        screenAlpha = 0f;
        textAlpha = 0f;
        currentMessage = "";

        // Silence after the boss dies.
        yield return new WaitForSecondsRealtime(silenceDuration);

        if (skipRequested)
            yield break;

        // Reality glitches.
        float[] flickers =
        {
            0.9f, 0.05f, 1f, 0.1f,
            0.85f, 0f, 1f, 0.15f,
            0.9f, 0f
        };

        for (int i = 0; i < flickers.Length; i++)
        {
            if (skipRequested)
                yield break;

            screenAlpha = flickers[i];

            PlayGlitch();

            // Briefly reveal the normal patient.
            if (i == 5 &&
                bossSpriteRenderer != null &&
                normalPatientSprite != null)
            {
                bossSpriteRenderer.sprite = normalPatientSprite;
            }

            yield return new WaitForSecondsRealtime(
                Random.Range(0.06f, 0.16f)
            );
        }

        screenAlpha = 0f;

        if (skipRequested)
            yield break;

        yield return new WaitForSecondsRealtime(revealDuration);

        // Distant hospital conversation.
        // [quietly, concerned] Doctor:
        yield return ShowLine(
            "He's still asleep...",
            2.2f,
            distantDoctorLine
        );

        // [softly, worried] Nurse:
        yield return ShowLine(
            "Should we try again?",
            2.2f,
            nurseLine
        );

        if (skipRequested)
            yield break;

        // Fade to black.
        currentMessage = "";
        textAlpha = 0f;

        yield return FadeScreen(1f, fadeDuration);

        if (skipRequested)
            yield break;

        // Start the procedural heartbeat.
        heartbeatSource.volume = heartbeatVolume;
        heartbeatSource.Play();

        // [gently, slowly] Doctor:
        yield return ShowLine(
            "Can you hear me?",
            2.8f,
            doctorCanYouHear
        );

        // [warmly, reassuring] Doctor:
        yield return ShowLine(
            "You're safe. You're in the hospital.",
            4f,
            doctorSafe
        );

        // [softly, relieved] Doctor:
        yield return ShowLine(
            "Welcome back.",
            3f,
            doctorWelcomeBack
        );

        if (skipRequested)
            yield break;

        // Final chapter title.
        yield return ShowLine(
            "THE NIGHT SHIFT",
            3f,
            null,
            titleTextSize
        );

        yield return ShowLine(
            "CHAPTER 3",
            1.8f,
            null,
            normalTextSize
        );

        yield return ShowLine(
            "WAKE UP",
            2.5f,
            null,
            titleTextSize
        );

        if (skipRequested)
            yield break;

        // Fade into credits.
        currentMessage = "";
        textAlpha = 0f;

        yield return FadeScreen(1f, fadeDuration);

        heartbeatSource.Stop();

        yield return PlayCredits();

        yield return FinishEnding();
    }

    private IEnumerator ShowLine(
        string message,
        float duration,
        AudioClip voiceClip,
        int fontSize = -1)
    {
        if (skipRequested)
            yield break;

        currentMessage = message;
        currentTextSize = fontSize > 0 ? fontSize : normalTextSize;

        textAlpha = 0f;

        if (voiceClip != null)
            voiceSource.PlayOneShot(voiceClip, voiceVolume);

        float elapsed = 0f;
        float fadeIn = 0.3f;
        float fadeOut = 0.3f;

        while (elapsed < fadeIn)
        {
            if (skipRequested)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            textAlpha = Mathf.Clamp01(elapsed / fadeIn);

            yield return null;
        }

        textAlpha = 1f;

        float holdTime = Mathf.Max(0f, duration - fadeIn - fadeOut);
        elapsed = 0f;

        while (elapsed < holdTime)
        {
            if (skipRequested)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        elapsed = 0f;

        while (elapsed < fadeOut)
        {
            if (skipRequested)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            textAlpha = 1f - Mathf.Clamp01(elapsed / fadeOut);

            yield return null;
        }

        textAlpha = 0f;
        currentMessage = "";
    }

    private IEnumerator FadeScreen(float target, float duration)
    {
        float start = screenAlpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            screenAlpha = Mathf.Lerp(
                start,
                target,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        screenAlpha = target;
    }

    private void PlayGlitch()
    {
        if (generatedGlitch == null)
            return;

        glitchSource.PlayOneShot(generatedGlitch, glitchVolume);
    }

    private IEnumerator PlayCredits()
    {
        creditsRunning = true;
        creditsPosition = Screen.height;

        float elapsed = 0f;

        while (elapsed < creditsDuration)
        {
            if (skipRequested)
                break;

            elapsed += Time.unscaledDeltaTime;

            creditsPosition -=
                creditsScrollSpeed * Time.unscaledDeltaTime;

            yield return null;
        }

        creditsRunning = false;
    }

    private IEnumerator FinishEnding()
    {
        if (loadingMenu)
            yield break;

        loadingMenu = true;
        skipRequested = true;
        creditsRunning = false;

        currentMessage = "";
        textAlpha = 0f;

        voiceSource.Stop();
        glitchSource.Stop();
        heartbeatSource.Stop();

        yield return FadeScreen(1f, fadeDuration);

        currentMessage = "THANK YOU FOR PLAYING";
        currentTextSize = normalTextSize;
        textAlpha = 0f;

        float elapsed = 0f;

        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime;
            textAlpha = Mathf.Clamp01(elapsed / 1f);

            yield return null;
        }

        textAlpha = 1f;

        yield return new WaitForSecondsRealtime(menuReturnDelay);

        currentMessage = "";
        textAlpha = 0f;

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                "[BossEndingCutscene] Cannot load scene: " +
                mainMenuSceneName,
                this
            );

            loadingMenu = false;
            yield break;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }

    // Generates a short electronic distortion sound.
    private AudioClip GenerateGlitchSound()
    {
        int sampleRate = 44100;
        float duration = 0.3f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);

        float[] samples = new float[sampleCount];

        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;

            float noise = Random.Range(-1f, 1f);

            float frequency = Random.Range(100f, 1800f);
            phase += 2f * Mathf.PI * frequency / sampleRate;

            float tone = Mathf.Sin(phase);

            float envelope = Mathf.Sin(
                Mathf.PI * time / duration
            );

            float gate = Random.value > 0.25f ? 1f : 0f;

            samples[i] = (
                noise * 0.65f + tone * 0.35f
            ) * envelope * gate * 0.7f;
        }

        AudioClip clip = AudioClip.Create(
            "Procedural Glitch",
            sampleCount,
            1,
            sampleRate,
            false
        );

        clip.SetData(samples, 0);

        return clip;
    }

    // Generates a repeating low-frequency heartbeat.
    private AudioClip GenerateHeartbeatSound()
    {
        int sampleRate = 44100;
        float duration = 1.1f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);

        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;

            float firstBeat = HeartPulse(time, 0.08f);
            float secondBeat = HeartPulse(time, 0.32f);

            samples[i] = (firstBeat + secondBeat) * 0.75f;
        }

        AudioClip clip = AudioClip.Create(
            "Procedural Heartbeat",
            sampleCount,
            1,
            sampleRate,
            true
        );

        clip.SetData(samples, 0);

        return clip;
    }

    private float HeartPulse(float time, float startTime)
    {
        float localTime = time - startTime;

        if (localTime < 0f || localTime > 0.18f)
            return 0f;

        float envelope = Mathf.Exp(-localTime * 22f);

        float lowTone = Mathf.Sin(
            2f * Mathf.PI * 55f * localTime
        );

        float highTone = Mathf.Sin(
            2f * Mathf.PI * 90f * localTime
        );

        return (lowTone * 0.7f + highTone * 0.3f) * envelope;
    }

    private void OnGUI()
    {
        if (blackTexture == null)
            return;

        // Black overlay.
        GUI.color = new Color(1f, 1f, 1f, screenAlpha);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            blackTexture
        );

        GUI.color = Color.white;

        // Dialogue and title text.
        if (!string.IsNullOrEmpty(currentMessage) && textAlpha > 0f)
        {
            if (messageStyle == null)
            {
                messageStyle = new GUIStyle(GUI.skin.label);
                messageStyle.alignment = TextAnchor.MiddleCenter;
                messageStyle.wordWrap = true;
            }

            messageStyle.fontSize = Mathf.RoundToInt(currentTextSize);

            messageStyle.normal.textColor =
                new Color(1f, 1f, 1f, textAlpha);

            GUI.Label(
                new Rect(
                    Screen.width * 0.1f,
                    Screen.height * 0.35f,
                    Screen.width * 0.8f,
                    Screen.height * 0.3f
                ),
                currentMessage,
                messageStyle
            );
        }

        // Credits.
        if (creditsRunning)
        {
            if (creditsStyle == null)
            {
                creditsStyle = new GUIStyle(GUI.skin.label);
                creditsStyle.alignment = TextAnchor.MiddleCenter;
                creditsStyle.wordWrap = true;
            }

            creditsStyle.fontSize = creditsTextSize;
            creditsStyle.normal.textColor = Color.white;

            float lineHeight = 55f;

            for (int i = 0; i < credits.Length; i++)
            {
                float y = creditsPosition + i * lineHeight;

                GUI.Label(
                    new Rect(
                        Screen.width * 0.1f,
                        y,
                        Screen.width * 0.8f,
                        lineHeight
                    ),
                    credits[i],
                    creditsStyle
                );
            }
        }

        // Skip button.
        if (allowSkipping && endingStarted && !loadingMenu)
        {
            if (skipStyle == null)
            {
                skipStyle = new GUIStyle(GUI.skin.button);
                skipStyle.fontSize = 18;
                skipStyle.fontStyle = FontStyle.Bold;
            }

            Rect skipRect = new Rect(
                Screen.width - skipButtonWidth - 25,
                25,
                skipButtonWidth,
                skipButtonHeight
            );

            if (GUI.Button(skipRect, "SKIP", skipStyle))
            {
                if (!skipRequested)
                {
                    skipRequested = true;

                    StopAllCoroutines();
                    StartCoroutine(FinishEnding());
                }
            }
        }

        GUI.color = Color.white;
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.onDeath.RemoveListener(BeginEnding);

        if (generatedGlitch != null)
            Destroy(generatedGlitch);

        if (generatedHeartbeat != null)
            Destroy(generatedHeartbeat);

        if (blackTexture != null)
            Destroy(blackTexture);
    }
}
