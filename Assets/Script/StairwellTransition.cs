
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StairwellTransition : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string sceneName = "Map Boss";
    [SerializeField] private bool locked = false;
    [SerializeField] private string lockedMessage = "The stairwell is locked.";

    [Header("Prompt")]
    [SerializeField] private string promptMessage = "[E] Go upstairs";

    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.8f;

    private bool playerInside;
    private bool transitioning;

    public void Unlock()
    {
        locked = false;

        if (playerInside)
            ShowPrompt();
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

            StartCoroutine(FadeAndLoadScene());
        }
    }

    private CanvasGroup CreateFallbackFade()
    {
        GameObject canvasObject = new GameObject("StairwellFadeCanvas");

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        CanvasGroup group = canvasObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        GameObject imageObject = new GameObject("Black");
        imageObject.transform.SetParent(canvasObject.transform, false);

        Image image = imageObject.AddComponent<Image>();
        image.color = Color.black;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return group;
    }

    private IEnumerator FadeAndLoadScene()
    {
        if (transitioning)
            yield break;

        transitioning = true;
        GameState.InputLocked = true;

        if (fadeGroup == null)
            fadeGroup = CreateFallbackFade();

        fadeGroup.blocksRaycasts = true;
        fadeGroup.interactable = true;

        if (HudMessage.Instance != null)
            HudMessage.Instance.HidePrompt(this);

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "[StairwellTransition] Scene '" + sceneName +
                "' cannot be loaded. Check Build Profiles.",
                this
            );

            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;

            GameState.InputLocked = false;
            transitioning = false;
            yield break;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void ShowPrompt()
    {
        if (HudMessage.Instance != null)
            HudMessage.Instance.ShowPrompt(promptMessage, this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null)
            return;

        playerInside = true;
        ShowPrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null)
            return;

        playerInside = false;

        if (HudMessage.Instance != null)
            HudMessage.Instance.HidePrompt(this);
    }

    private void OnDestroy()
    {
        if (HudMessage.Instance != null)
            HudMessage.Instance.HidePrompt(this);
    }
}
