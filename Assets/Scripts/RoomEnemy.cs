using UnityEngine;
using UnityEngine.SceneManagement;

public class RoomEnemy : MonoBehaviour
{
    string id;

    void Awake()
    {
        if (GetComponentInParent<EnemySpawner>() != null)
            return;

        Vector3 position = transform.position;
        id = SceneManager.GetActiveScene().name + "/" + name + "/" + Mathf.RoundToInt(position.x * 10f) + "/" + Mathf.RoundToInt(position.y * 10f);
        if (SaveSystem.IsDefeated(id))
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        GetComponent<Health>().OnDied += () => SaveSystem.MarkDefeated(id);
    }
}
