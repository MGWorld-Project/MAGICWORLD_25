using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab; // Assign the player prefab in Inspector
    [SerializeField] private Transform spawnPoint;    // Assign a spawn point in Inspector

    private void Start()
    {
        SpawnPlayer();
    }

    private void SpawnPlayer()
    {
        if (playerPrefab != null && spawnPoint != null)
        {
            Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);
        }
        else
        {
            Debug.LogError("SpawnManager: PlayerPrefab or SpawnPoint is not assigned.");
        }
    }
}
