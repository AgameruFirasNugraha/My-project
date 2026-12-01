using System.Collections;
using UnityEngine;

public class SpawnPlayer : MonoBehaviour
{
    [Header("Opsional: isi kalau mau bisa Play langsung dari scene ini")]
    [SerializeField] private GameObject playerSystemPrefab;

    private IEnumerator Start()
    {
        yield return null; // tunggu duplikat dihapus

        GameObject root = GetOrCreatePlayerRoot();
        if (root == null) yield break;

        Vector2 target = transform.position;

        TeleportTo(root, target);

        yield return new WaitForFixedUpdate();
        if (root == null) yield break;
        TeleportTo(root, target);

        yield return null;
        if (root == null) yield break;
        TeleportTo(root, target);

        Transform p = GetPlayerTransform(root);
        Debug.Log($"[SpawnPlayer] selesai. target={target}, Player={(Vector2)p.position}");

        float t = 0f;
        while (t < 2f && root != null)
        {
            yield return new WaitForSeconds(0.25f);
            t += 0.25f;
            Debug.Log($"[SpawnPlayer] +{t:0.00}s Player={(Vector2)p.position}");
        }
    }

    private GameObject GetOrCreatePlayerRoot()
    {
        if (PersistentPlayer.Instance != null)
            return PersistentPlayer.Instance.gameObject;

        if (playerSystemPrefab == null)
        {
            Debug.LogError("[SpawnPlayer] Player tidak ada dan prefab kosong.");
            return null;
        }

        Instantiate(playerSystemPrefab);
        return PersistentPlayer.Instance != null ? PersistentPlayer.Instance.gameObject : null;
    }

    private static Transform GetPlayerTransform(GameObject root)
    {
        PlayerController pc = root.GetComponentInChildren<PlayerController>();
        return pc != null ? pc.transform : root.transform;
    }

    private static void TeleportTo(GameObject root, Vector2 target)
    {
        Transform pivot = GetPlayerTransform(root);
        Vector3 delta = new Vector3(target.x - pivot.position.x, target.y - pivot.position.y, 0f);

        Rigidbody2D[] bodies = root.GetComponentsInChildren<Rigidbody2D>();
        foreach (Rigidbody2D rb in bodies) rb.simulated = false;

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
    }
}