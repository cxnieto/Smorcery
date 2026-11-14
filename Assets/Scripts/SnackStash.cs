using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SnackStash : MonoBehaviour
{
    public string stashId = "Stash01";
    public Transform player;
    public Transform[] snacks;
    public SpriteRenderer glow;
    public ParticleSystem sparkles;
    public Vector2 spawnOffset = new Vector2(1.2f, 0f);

    bool playerInside;

    void Awake()
    {
        SetGlow(0f);
        if (player != null && SaveSystem.GetScene() == SceneManager.GetActiveScene().name && SaveSystem.GetStash() == stashId)
            player.position = transform.position + (Vector3)spawnOffset;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger || playerInside)
            return;

        PlayerController controller = other.GetComponentInParent<PlayerController>();
        if (controller == null)
            return;

        playerInside = true;
        Rest(controller);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.isTrigger && other.GetComponentInParent<PlayerController>() != null)
            playerInside = false;
    }

    void Rest(PlayerController controller)
    {
        controller.GetComponent<Health>().Heal();
        PlayerMagic magic = controller.GetComponent<PlayerMagic>();
        if (magic != null)
            magic.ResetBurn();

        SaveSystem.Save(SceneManager.GetActiveScene().name, stashId);
        sparkles.Play();
        StopAllCoroutines();
        StartCoroutine(Bounce());
    }

    IEnumerator Bounce()
    {
        float time = 0f;
        while (time < 1f)
        {
            time += Time.deltaTime;
            for (int i = 0; i < snacks.Length; i++)
            {
                float t = Mathf.Clamp01(time * 3f - i * 0.25f);
                float squash = Mathf.Sin(t * Mathf.PI) * 0.2f;
                snacks[i].localScale = new Vector3(1f + squash, 1f - squash, 1f);
            }
            SetGlow(1f - time);
            yield return null;
        }
        SetGlow(0.25f);
    }

    void SetGlow(float alpha)
    {
        Color color = glow.color;
        color.a = alpha;
        glow.color = color;
    }
}
