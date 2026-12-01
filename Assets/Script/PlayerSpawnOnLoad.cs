using UnityEngine;

// Dinonaktifkan. Posisi player sekarang diatur hanya oleh SpawnPlayer di tiap scene.
public class PlayerSpawnOnLoad : MonoBehaviour
{
    [SerializeField] private string spawnObjectName = "SpawnPlayer";
    [SerializeField] private Vector3 fallbackPosition = Vector3.zero;
}