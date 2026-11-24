using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemySpawner : MonoBehaviour
{
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints;
    public LevelExit[] arrivalPortals;
    public int perWave = 3;
    public int maxAlive = 8;

    List<GameObject> alive = new List<GameObject>();

    void Start()
    {
        if (SaveSystem.GetScene() != SceneManager.GetActiveScene().name || SaveSystem.GetStash() != "")
            return;

        foreach (LevelExit portal in arrivalPortals)
            if (portal.Id == SaveSystem.GetEntry() && SaveSystem.TakeArrivalWave())
            {
                Spawn();
                return;
            }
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
