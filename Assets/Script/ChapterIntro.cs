using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChapterIntro : MonoBehaviour
{
    [SerializeField] private CanvasGroup overlay;
    [SerializeField] private TMP_Text introText;
    [SerializeField] private AudioSource radioAudio;
    [SerializeField] private Button skipButton;
    [SerializeField] private string nextSceneName = "Game";

    private bool skipped;
    private bool loading;

    private IEnumerator Start()
    {
        if (overlay == null || introText == null)
        {
            Debug.LogError("ChapterIntro needs its Overlay and Intro Text assigned.");
            yield break;
        }

        GameState.InputLocked = true;

        overlay.alpha = 1f;
        overlay.interactable = true;
        overlay.blocksRaycasts = true;

        if (skipButton != null) { skipButton.onClick.AddListener(Skip); }

        introText.text = "CHAPTER 1\nTHE CALL";
        yield return Wait(3f);
        if (skipped) { yield break; }

        introText.text =
            "RADIO: Unit 12, this is dispatch. We've had a report of a disturbance in the east wing. Staff are on site. Check in at reception before entering the ward. Call us when you arrive.";

        if (radioAudio != null && radioAudio.clip != null)
        {
            radioAudio.Play();
            yield return Wait(radioAudio.clip.length + 0.5f);
        }
        else
        {
            Debug.LogWarning("Radio Audio or its clip is not assigned. Showing the radio subtitle for 5 seconds.");
            yield return Wait(5f);
        }
        if (skipped) { yield break; }

        introText.text = "OBJECTIVE\nInvestigate the disturbance.";
        yield return Wait(3f);
        if (skipped) { yield break; }

        Finish();
    }

    void Update()
    {
        // keyboard shortcuts as well as the button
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
        if (loading) { return; }
        skipped = true;

        if (radioAudio != null) { radioAudio.Stop(); }

        Finish();
    }

    void Finish()
    {
        if (loading) { return; }
        loading = true;

        GameState.InputLocked = false;
        SceneManager.LoadScene(nextSceneName);
    }

    void OnDestroy()
    {
        GameState.InputLocked = false;
    }
}