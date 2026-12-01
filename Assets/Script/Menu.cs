
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string gameSceneName = "Chapter1";

    public void PlayGame()
    {
        Debug.Log("Play pressed");

        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Debug.Log("Quit pressed");

#if UNITY_EDITOR
        // Stop Play Mode when testing inside Unity.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // Close the actual game application.
        Application.Quit();
#endif
    }
}
