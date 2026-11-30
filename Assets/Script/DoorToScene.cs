using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DoorToScene : MonoBehaviour
{
    [SerializeField] private string sceneName = "Map Inside";
    [SerializeField] private bool locked = true;
    [SerializeField] private string lockedMessage = "The door is locked.";
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.8f;

    private bool playerInside;
    private bool transitioning;

    public void Unlock()
    {
        locked = false;
        if (playerInside) ShowPrompt();
    }

    private void Update()
    {
        if (!playerInside || transitioning) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (locked)
            {
                if (HudMessage.Instance != null)
                    HudMessage.Instance.ShowMessage(lockedMessage);
            }
            else
            {
                StartCoroutine(FadeAndLoadScene());
            }
        }
    }

    // Bikin overlay hitam otomatis kalau fadeGroup belum di-assign
    private CanvasGroup CreateFallbackFade()
    {
        var go = new GameObject("AutoFadeCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        var cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        var imgObj = new GameObject("Black");
        imgObj.transform.SetParent(go.transform, false);
        var img = imgObj.AddComponent<Image>();
        img.color = Color.black;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        return cg;
    }

    private IEnumerator FadeAndLoadScene()
    {
        transitioning = true;

        if (fadeGroup == null)
        {
            Debug.LogWarning("Fade Group belum di-assign, pakai fade otomatis.", this);
            fadeGroup = CreateFallbackFade();
        }

        fadeGroup.blocksRaycasts = true;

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
            Debug.LogError($"Scene '{sceneName}' nggak ada di Build Profiles / nama salah.", this);
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            transitioning = false;
            yield break;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void ShowPrompt()
    {
        if (HudMessage.Instance != null)
            HudMessage.Instance.ShowPrompt("[E] Enter building", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
        playerInside = true;
        ShowPrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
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