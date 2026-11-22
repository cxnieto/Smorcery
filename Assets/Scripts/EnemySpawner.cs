using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemySpawner : MonoBehaviour
{
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints;
    public int perWave = 3;
    public int maxAlive = 8;
    public bool spawnOnArrival = true;

    List<GameObject> alive = new List<GameObject>();

    void OnEnable()
    {
        GameEvents.OnPortalUsed += OnPortalUsed;
    }

    void OnDisable()
    {
        GameEvents.OnPortalUsed -= OnPortalUsed;
    }

    void Start()
    {
        if (spawnOnArrival && SaveSystem.GetScene() == SceneManager.GetActiveScene().name && SaveSystem.GetStash() == "" && SaveSystem.TakeArrivalWave())
            Spawn();
    }

    void OnPortalUsed(LevelExit portal)
    {
        if (portal.destination != null)
            Spawn();
    }

    public void Spawn()
    {
        alive.RemoveAll(enemy => enemy == null);
        int start = Random.Range(0, spawnPoints.Length);

        for (int i = 0; i < perWave && alive.Count < maxAlive; i++)
        {
            Transform point = spawnPoints[(start + i) % spawnPoints.Length];
            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            GameObject enemy = Instantiate(prefab, point.position, Quaternion.identity, transform);
            alive.Add(enemy);
            GameEvents.OnEnemySpawned?.Invoke(enemy);
        }
    }
}
