using System.Collections;
using UnityEngine;

public class SpawnPlayer : MonoBehaviour
{
    [Header("Opsional: isi kalau mau bisa Play langsung dari scene ini")]
    [SerializeField] private GameObject playerSystemPrefab;

    private IEnumerator Start()
    {
        PlayerController player = GetOrCreatePlayer();
        if (player == null) yield break;

        // Pindah sekali di awal
        TeleportTo(player, transform.position);

        // Pindah lagi setelah satu step fisika, supaya tidak ditimpa
        // script lain yang berjalan di Start/Awake pada frame yang sama
        yield return new WaitForFixedUpdate();
        TeleportTo(player, transform.position);

        Debug.Log($"[SpawnPlayer] Player dipindah ke {(Vector2)transform.position} " +
                  $"(scene: {gameObject.scene.name})");
    }

    private PlayerController GetOrCreatePlayer()
    {
        PlayerController player = PlayerController.Instance != null
            ? PlayerController.Instance
            : FindAnyObjectByType<PlayerController>();

        if (player != null) return player;

        if (playerSystemPrefab == null)
        {
            Debug.LogError("[SpawnPlayer] Player tidak ada dan prefab kosong.");
            return null;
        }

        Instantiate(playerSystemPrefab);
        return PlayerController.Instance != null
            ? PlayerController.Instance
            : FindAnyObjectByType<PlayerController>();
    }

    private static void TeleportTo(PlayerController player, Vector2 target)
    {
        if (player.TryGetComponent(out Rigidbody2D rb))
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.position = target;
        }

        player.transform.position = new Vector3(target.x, target.y, player.transform.position.z);
        Physics2D.SyncTransforms();
    }
}