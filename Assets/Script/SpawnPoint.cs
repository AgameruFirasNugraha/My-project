
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

public class SpawnPlayer : MonoBehaviour
{
    [Header("Optional: assign only for testing this scene directly")]
    [SerializeField] private GameObject playerSystemPrefab;

    private IEnumerator Start()
    {
        GameState.InputLocked = true;

        // Wait one frame so the persistent player can initialize.
        yield return null;

        GameObject root = GetPlayerRoot();

        if (root == null)
        {
            Debug.LogError(
                "[SpawnPlayer] No player found. Assign the PlayerSystem prefab if testing this scene directly.",
                this
            );

            GameState.InputLocked = false;
            yield break;
        }

        Transform playerTransform = GetPlayerTransform(root);

        Vector3 oldPosition = playerTransform.position;
        Vector3 targetPosition = transform.position;

        Vector3 delta = targetPosition - oldPosition;

        // Temporarily stop physics while moving the player.
        Rigidbody2D[] bodies = root.GetComponentsInChildren<Rigidbody2D>();

        foreach (Rigidbody2D rb in bodies)
            rb.simulated = false;

        root.transform.position += delta;

        Physics2D.SyncTransforms();

        foreach (Rigidbody2D rb in bodies)
        {
            rb.position = rb.transform.position;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = true;
        }

        Physics2D.SyncTransforms();

        // Update Cinemachine immediately.
        CinemachineCamera cam =
            root.GetComponentInChildren<CinemachineCamera>();

        if (cam != null)
        {
            cam.OnTargetObjectWarped(cam.Follow, delta);
            cam.PreviousStateIsValid = false;
        }

        Debug.Log(
            "[SpawnPlayer] Spawned player at " + targetPosition,
            this
        );

        yield return new WaitForFixedUpdate();

        GameState.InputLocked = false;
    }

    private GameObject GetPlayerRoot()
    {
        if (PersistentPlayer.Instance != null)
            return PersistentPlayer.Instance.gameObject;

        if (playerSystemPrefab == null)
            return null;

        GameObject created = Instantiate(playerSystemPrefab);

        return created;
    }

    private static Transform GetPlayerTransform(GameObject root)
    {
        PlayerController controller =
            root.GetComponentInChildren<PlayerController>();

        return controller != null ? controller.transform : root.transform;
    }
}
