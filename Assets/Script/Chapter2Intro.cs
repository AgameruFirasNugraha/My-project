
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Chapter2Intro : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup overlay;
    [SerializeField] private TMP_Text introText;
    [SerializeField] private AudioSource radioAudio;
    [SerializeField] private Button skipButton;

    [Header("Scene Settings")]
    [SerializeField] private string nextSceneName = "Map Inside";

    [Header("Timing")]
    [SerializeField] private float chapterTitleDuration = 3f;
    [SerializeField] private float objectiveDuration = 3f;
    [SerializeField] private float fallbackDialogueDuration = 4f;

    private bool skipped;
    private bool loading;

    private void Awake()
    {
        GameState.InputLocked = true;
    }

    private IEnumerator Start()
    {
        GameState.InputLocked = true;

        if (overlay == null || introText == null)
        {
            Debug.LogError(
                "Chapter2Intro: Assign Overlay and Intro Text in the Inspector.",
                this
            );

            GameState.InputLocked = false;
            yield break;
        }

        overlay.alpha = 1f;
        overlay.interactable = true;
        overlay.blocksRaycasts = true;

        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(Skip);
            skipButton.onClick.AddListener(Skip);
        }

        // Chapter title
        introText.text = "CHAPTER 2\nTHE WARDS";

        yield return Wait(chapterTitleDuration);

        if (skipped)
            yield break;

        // Player dialogue
        introText.text =
            "Okay… okay. Breathe.\n" +
            "Just the ground floor. Check the rooms. Find the key. " +
            "Then I can get upstairs.\n" +
            "One room at a time.";

        // Radio voice
        if (radioAudio != null && radioAudio.clip != null)
        {
            radioAudio.Play();
            yield return Wait(radioAudio.clip.length);
        }
        else
        {
            yield return Wait(fallbackDialogueDuration);
        }

        if (skipped)
            yield break;

        // Objective
        introText.text =
            "OBJECTIVE\n" +
            "Search the ground-floor rooms.\n" +
            "Find the stairwell key.\n" +
            "Reach the upper floor.";

        yield return Wait(objectiveDuration);

        if (skipped)
            yield break;

        Finish();
    }

    private void Update()
    {
        if (loading || Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame ||
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Skip();
        }
    }

    private IEnumerator Wait(float seconds)
    {
        while (seconds > 0f && !skipped)
        {
            seconds -= Time.unscaledDeltaTime;
            yield return null;
        }
    }

    public void Skip()
    {
        if (loading || skipped)
            return;

        skipped = true;

        if (radioAudio != null)
            radioAudio.Stop();

        Finish();
    }

    private void Finish()
    {
        if (loading)
            return;

        loading = true;

        if (radioAudio != null)
            radioAudio.Stop();

        // Keep controls locked.
        // Map Inside's SpawnPlayer will unlock them after spawning.
        GameState.InputLocked = true;

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError(
                "Chapter2Intro: Scene '" + nextSceneName +
                "' is not in Build Profiles or the name is incorrect.",
                this
            );

            loading = false;
            GameState.InputLocked = false;
            return;
        }

        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        if (skipButton != null)
            skipButton.onClick.RemoveListener(Skip);

        if (!loading)
            GameState.InputLocked = false;
    }
}
