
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

    void Awake()
    {
        // Lock player controls immediately.
        GameState.InputLocked = true;
    }

    private IEnumerator Start()
    {
        if (overlay == null || introText == null)
        {
            Debug.LogError(
                "Chapter2Intro: Assign the Overlay and Intro Text in the Inspector.",
                this
            );

            GameState.InputLocked = false;
            yield break;
        }

        // Prepare the intro screen.
        GameState.InputLocked = true;

        overlay.alpha = 1f;
        overlay.interactable = true;
        overlay.blocksRaycasts = true;

        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(Skip);
            skipButton.onClick.AddListener(Skip);
        }

        // CHAPTER TITLE
        introText.text = "CHAPTER 2\nTHE WARDS";

        yield return Wait(chapterTitleDuration);

        if (skipped) yield break;

        // PLAYER DIALOGUE
        introText.text =
            "Okay… okay. Breathe.\n" +
            "Just the ground floor. Check the rooms. Find the key. " +
            "Then I can get upstairs.\n" +
            "One room at a time.";

        // RADIO VOICE
        if (radioAudio != null && radioAudio.clip != null)
        {
            radioAudio.Play();

            yield return Wait(radioAudio.clip.length);
        }
        else
        {
            yield return Wait(fallbackDialogueDuration);
        }

        if (skipped) yield break;

        // OBJECTIVE SCREEN
        introText.text =
            "OBJECTIVE\n" +
            "Search the ground-floor rooms.\n" +
            "Find the stairwell key.\n" +
            "Reach the upper floor.";

        yield return Wait(objectiveDuration);

        if (skipped) yield break;

        // FINISH INTRO
        Finish();
    }

    void Update()
    {
        if (loading) return;

        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame ||
             Keyboard.current.spaceKey.wasPressedThisFrame))
        {
            Skip();
        }
    }

    IEnumerator Wait(float seconds)
    {
        while (seconds > 0f && !skipped)
        {
            seconds -= Time.unscaledDeltaTime;
            yield return null;
        }
    }

    public void Skip()
    {
        if (loading || skipped) return;

        skipped = true;

        if (radioAudio != null)
        {
            radioAudio.Stop();
        }

        Finish();
    }

    void Finish()
    {
        if (loading) return;

        loading = true;

        // Stop intro audio.
        if (radioAudio != null)
        {
            radioAudio.Stop();
        }

        // Restore player controls.
        GameState.InputLocked = false;

        // Load the gameplay scene.
        SceneManager.LoadScene(nextSceneName);
    }

    void OnDestroy()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(Skip);
        }

        // Safety unlock if the intro object is destroyed unexpectedly.
        if (!loading)
        {
            GameState.InputLocked = false;
        }
    }
}
