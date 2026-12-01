
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class StairwellTransition : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string sceneName = "Map Boss";
    [SerializeField] private bool locked = false;
    [SerializeField] private string lockedMessage = "The stairwell is locked.";

    [Header("Cutscene Timing")]
    [SerializeField] private float openingFadeDuration = 1.2f;
    [SerializeField] private float messageDuration = 1.5f;
    [SerializeField] private float messageFadeDuration = 0.2f;
    [SerializeField] private float messageGap = 0.4f;

    [Header("Nightmare Messages")]
    [SerializeField] private string[] nightmareMessages =
    {
        "WAKE UP.",
        "YOU NEED TO WAKE UP.",
        "NONE OF THIS IS REAL.",
        "CAN YOU HEAR ME?",
        "PLEASE... WAKE UP."
    };

    [Header("Flicker Settings")]
    [SerializeField] private int flickersPerMessage = 3;
    [SerializeField] private float minimumFlickerTime = 0.04f;
    [SerializeField] private float maximumFlickerTime = 0.15f;
    [SerializeField] private float glitchIntensity = 12f;

    [Header("Final Sequence")]
    [SerializeField] private int finalFlickerCount = 9;
    [SerializeField] private float finalFlickerSpeed = 0.07f;
    [SerializeField] private float finalBlackoutDuration = 2f;

    [Header("Text Appearance")]
    [SerializeField] private int fontSize = 48;
    [SerializeField] private Color textColor = Color.white;

    [Header("Procedural Glitch Audio")]
    [SerializeField] private bool enableGlitchAudio = true;
    [SerializeField, Range(0f, 1f)] private float glitchVolume = 0.55f;
    [SerializeField] private float openingGlitchVolume = 0.7f;
    [SerializeField] private float finalGlitchVolume = 0.9f;

    private bool playerInside;
    private bool transitioning;

    private float screenAlpha;
    private float textAlpha;
    private string currentMessage = "";

    private Vector2 glitchOffset;

    private Texture2D blackTexture;
    private GUIStyle textStyle;

    private AudioSource glitchSource;
    private AudioClip[] glitchClips;

    private void Awake()
    {
        // Create full-screen black texture.
        blackTexture = new Texture2D(1, 1);
        blackTexture.SetPixel(0, 0, Color.black);
        blackTexture.Apply();

        // Configure text.
        textStyle = new GUIStyle();
        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.fontStyle = FontStyle.Bold;
        textStyle.wordWrap = true;
        textStyle.normal.textColor = textColor;

        // Create audio source automatically.
        glitchSource = GetComponent<AudioSource>();

        if (glitchSource == null)
            glitchSource = gameObject.AddComponent<AudioSource>();

        glitchSource.playOnAwake = false;
        glitchSource.loop = false;
        glitchSource.spatialBlend = 0f;
        glitchSource.volume = glitchVolume;

        // Generate glitch sounds without external audio files.
        if (enableGlitchAudio)
            GenerateGlitchSounds();
    }

    private void GenerateGlitchSounds()
    {
        glitchClips = new AudioClip[3];

        glitchClips[0] = CreateGlitchClip("Glitch_Static", 0);
        glitchClips[1] = CreateGlitchClip("Glitch_Radio", 1);
        glitchClips[2] = CreateGlitchClip("Glitch_Distorted", 2);
    }

    private AudioClip CreateGlitchClip(string clipName, int variation)
    {
        int sampleRate = 22050;
        float duration = variation == 2 ? 0.65f : 0.4f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);

        float[] samples = new float[sampleCount];

        float phase = 0f;
        float frequency = Random.Range(350f, 1100f);

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float progress = i / (float)sampleCount;

            // Irregular static bursts.
            float burst = Mathf.PerlinNoise(
                time * 45f + variation * 10f,
                0.5f
            );

            float noise = Random.Range(-1f, 1f);

            // Electronic buzzing tone.
            frequency += Random.Range(-25f, 25f);
            frequency = Mathf.Clamp(frequency, 180f, 1600f);

            phase += 2f * Mathf.PI * frequency / sampleRate;

            float buzz = Mathf.Sin(phase);

            // Distorted radio-like noise.
            float signal;

            if (variation == 0)
            {
                signal = noise * 0.8f + buzz * 0.2f;
            }
            else if (variation == 1)
            {
                signal = noise * 0.45f + buzz * 0.55f;
            }
            else
            {
                signal = noise * 0.65f + buzz * 0.35f;
            }

            // Random gaps create broken electrical interference.
            float gate = Random.value > 0.16f ? 1f : 0.15f;

            // Fade sound at beginning and end.
            float fadeIn = Mathf.Clamp01(progress * 15f);
            float fadeOut = Mathf.Clamp01((1f - progress) * 12f);

            float envelope = fadeIn * fadeOut;

            // Additional irregular pulses.
            float pulse = Mathf.Lerp(0.25f, 1f, burst);

            samples[i] = signal * gate * envelope * pulse * 0.65f;
        }

        AudioClip clip = AudioClip.Create(
            clipName,
            sampleCount,
            1,
            sampleRate,
            false
        );

        clip.SetData(samples, 0);

        return clip;
    }

    private void PlayGlitch(float intensity = 1f)
    {
        if (!enableGlitchAudio)
            return;

        if (glitchSource == null || glitchClips == null)
            return;

        AudioClip clip = glitchClips[
            Random.Range(0, glitchClips.Length)
        ];

        glitchSource.PlayOneShot(
            clip,
            Mathf.Clamp01(glitchVolume * intensity)
        );
    }

    private void Update()
    {
        if (!playerInside || transitioning)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (locked)
            {
                if (HudMessage.Instance != null)
                    HudMessage.Instance.ShowMessage(lockedMessage);

                return;
            }

            StartCoroutine(PlayCutscene());
        }
    }

    public void Unlock()
    {
        locked = false;

        if (playerInside && !transitioning)
            ShowPrompt();
    }

    private void ShowPrompt()
    {
        if (HudMessage.Instance != null)
            HudMessage.Instance.ShowPrompt("[E] Go upstairs", this);
    }

    private void HidePrompt()
    {
        if (HudMessage.Instance != null)
            HudMessage.Instance.HidePrompt(this);
    }

    private IEnumerator PlayCutscene()
    {
        if (transitioning)
            yield break;

        transitioning = true;
        GameState.InputLocked = true;

        HidePrompt();

        // Initial electrical interference.
        PlayGlitch(openingGlitchVolume);

        // Fade to black.
        yield return StartCoroutine(
            FadeScreen(0f, 1f, openingFadeDuration)
        );

        yield return new WaitForSecondsRealtime(0.8f);

        // Display nightmare messages.
        foreach (string message in nightmareMessages)
        {
            yield return StartCoroutine(ShowMessage(message));
        }

        // Final message.
        currentMessage = "WAKE UP!";
        textAlpha = 1f;

        PlayGlitch(finalGlitchVolume);

        // Rapid screen flashes and increasingly intense interference.
        for (int i = 0; i < finalFlickerCount; i++)
        {
            screenAlpha = (i % 2 == 0) ? 0f : 1f;

            glitchOffset = new Vector2(
                Random.Range(-glitchIntensity, glitchIntensity),
                Random.Range(-glitchIntensity, glitchIntensity)
            );

            PlayGlitch(finalGlitchVolume);

            yield return new WaitForSecondsRealtime(finalFlickerSpeed);
        }

        // Final permanent blackout.
        screenAlpha = 1f;
        textAlpha = 0f;
        currentMessage = "";

        // Abrupt silence.
        if (glitchSource != null)
            glitchSource.Stop();

        yield return new WaitForSecondsRealtime(finalBlackoutDuration);

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "[StairwellTransition] Cannot load scene: " + sceneName,
                this
            );

            yield return StartCoroutine(
                FadeScreen(1f, 0f, openingFadeDuration)
            );

            GameState.InputLocked = false;
            transitioning = false;

            if (playerInside)
                ShowPrompt();

            yield break;
        }

        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator ShowMessage(string message)
    {
        currentMessage = message;
        textAlpha = 0f;
        glitchOffset = Vector2.zero;

        // Glitch when the message appears.
        PlayGlitch(0.65f);

        // Fade message in.
        float elapsed = 0f;

        while (elapsed < messageFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            textAlpha = Mathf.Lerp(
                0f,
                1f,
                elapsed / messageFadeDuration
            );

            yield return null;
        }

        textAlpha = 1f;

        yield return new WaitForSecondsRealtime(messageDuration);

        // Random screen flashes with matching sounds.
        for (int i = 0; i < flickersPerMessage; i++)
        {
            screenAlpha = 0f;

            glitchOffset = new Vector2(
                Random.Range(-glitchIntensity, glitchIntensity),
                Random.Range(-glitchIntensity, glitchIntensity)
            );

            PlayGlitch(0.8f);

            yield return new WaitForSecondsRealtime(
                Random.Range(minimumFlickerTime, maximumFlickerTime)
            );

            screenAlpha = 1f;
            glitchOffset = Vector2.zero;

            yield return new WaitForSecondsRealtime(
                Random.Range(minimumFlickerTime, maximumFlickerTime)
            );
        }

        // Fade message out.
        elapsed = 0f;

        while (elapsed < messageFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            textAlpha = Mathf.Lerp(
                1f,
                0f,
                elapsed / messageFadeDuration
            );

            yield return null;
        }

        textAlpha = 0f;
        currentMessage = "";

        yield return new WaitForSecondsRealtime(messageGap);
    }

    private IEnumerator FadeScreen(
        float start,
        float target,
        float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            screenAlpha = Mathf.Lerp(
                start,
                target,
                elapsed / duration
            );

            yield return null;
        }

        screenAlpha = target;
    }

    private void OnGUI()
    {
        if (!transitioning)
            return;

        // Full-screen black overlay.
        if (screenAlpha > 0f)
        {
            Color previousColor = GUI.color;

            GUI.color = new Color(
                0f,
                0f,
                0f,
                Mathf.Clamp01(screenAlpha)
            );

            GUI.DrawTexture(
                new Rect(0, 0, Screen.width, Screen.height),
                blackTexture
            );

            GUI.color = previousColor;
        }

        // Centered message.
        if (!string.IsNullOrEmpty(currentMessage) && textAlpha > 0f)
        {
            Color previousColor = GUI.color;

            GUI.color = new Color(1f, 1f, 1f, textAlpha);

            textStyle.fontSize = Mathf.RoundToInt(
                fontSize * Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.5f)
            );

            Rect textRect = new Rect(
                0,
                0,
                Screen.width,
                Screen.height
            );

            textRect.x += glitchOffset.x;
            textRect.y += glitchOffset.y;

            GUI.Label(textRect, currentMessage, textStyle);

            GUI.color = previousColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null)
            return;

        playerInside = true;

        if (!transitioning)
            ShowPrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null)
            return;

        playerInside = false;
        HidePrompt();
    }

    private void OnDestroy()
    {
        HidePrompt();

        if (blackTexture != null)
            Destroy(blackTexture);

        if (glitchClips != null)
        {
            foreach (AudioClip clip in glitchClips)
            {
                if (clip != null)
                    Destroy(clip);
            }
        }
    }
}
