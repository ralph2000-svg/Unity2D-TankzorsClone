using UnityEngine;
using System.Collections;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public GameObject enemyPrefab;    // Drag your Enemy Tank prefab here
    public float spawnDelay = 3f;     // Time between an enemy dying and a new one appearing
    public int maxEnemiesAtOnce = 1;  // How many enemies this specific point handles

    [Header("Spawn Animation")]
    public GameObject spawnEffectPrefab; // Optional: An explosion or flash effect

    private GameObject currentEnemy;
    private bool isSpawning = false;

    void Start()
    {
        // Start the first spawn
        StartCoroutine(SpawnRoutine());
    }

    void Update()
    {
        // If the enemy we spawned is dead and we aren't already waiting to spawn
        if (currentEnemy == null && !isSpawning)
        {
            StartCoroutine(SpawnRoutine());
        }
    }

    IEnumerator SpawnRoutine()
    {
        isSpawning = true;

        // Wait for the delay (Tankzors feel)
        yield return new WaitForSeconds(spawnDelay);

        // Optional: Play an effect at the respawn point position
        if (spawnEffectPrefab != null)
        {
            Instantiate(spawnEffectPrefab, transform.position, Quaternion.identity);
        }

        // Spawn the enemy at the spawner's position
        currentEnemy = Instantiate(enemyPrefab, transform.position, Quaternion.identity);

        isSpawning = false;
    }
}