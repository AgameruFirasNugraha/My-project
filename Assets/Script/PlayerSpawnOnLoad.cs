using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawnOnLoad : MonoBehaviour
{
    [SerializeField] private string spawnObjectName = "SpawnPlayer";
    [SerializeField] private Vector3 fallbackPosition = Vector3.zero;

    private void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Vector3 target = fallbackPosition;

        GameObject spawn = GameObject.Find(spawnObjectName);
        if (spawn != null) target = spawn.transform.position;
        else Debug.LogWarning($"Object '{spawnObjectName}' nggak ada di scene '{scene.name}', pakai fallback {fallbackPosition}");

        target.z = transform.position.z;

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.position = target;
        }

        transform.position = target;
        Physics2D.SyncTransforms();

        Debug.Log($"[PlayerSpawnOnLoad] Player dipindah ke {target} di scene '{scene.name}'");
    }
}