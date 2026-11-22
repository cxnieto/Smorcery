using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SnackStash : MonoBehaviour
{
    public string stashId = "Stash01";
    public Transform player;
    public Transform[] snacks;
    public SpriteRenderer glow;
    public ParticleSystem sparkles;
    public Vector2 spawnOffset = new Vector2(1.2f, 0f);
    [TextArea] public string message = "{Interact} para descansar";
    public float readyAlpha = 0.5f;

    InputAction interactAction;
    PlayerController playerInside;
    string text;
    bool used;

    string Id => SceneManager.GetActiveScene().name + "/" + stashId;

    void Awake()
    {
        interactAction = InputSystem.actions.FindAction("Interact");
        text = message.Replace("{Interact}", interactAction.GetBindingDisplayString());
        used = SaveSystem.IsStashUsed(Id);
        SetGlow(used ? 0f : readyAlpha);

        if (player != null && SaveSystem.GetScene() == SceneManager.GetActiveScene().name && SaveSystem.GetStash() == stashId)
            player.position = transform.position + (Vector3)spawnOffset;
    }

    void Update()
    {
        if (!used && playerInside != null && interactAction.WasPressedThisFrame())
            Rest(playerInside);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger)
            return;

        PlayerController controller = other.GetComponentInParent<PlayerController>();
        if (controller == null)
            return;

        playerInside = controller;
        if (!used)
            GameEvents.OnHint?.Invoke(text);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerController>() == null)
            return;

        playerInside = null;
        GameEvents.OnHint?.Invoke("");
    }

    void Rest(PlayerController controller)
    {
        used = true;
        GameEvents.OnHint?.Invoke("");

        PlayerBody body = controller.GetComponent<PlayerBody>();
        if (body != null)
            body.Rejoin();
        controller.GetComponent<Health>().Heal();

        SaveSystem.MarkStashUsed(Id);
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
            SetGlow(Mathf.Max(0f, 1f - time));
            yield return null;
        }
        SetGlow(0f);
    }

    void SetGlow(float alpha)
    {
        Color color = glow.color;
        color.a = alpha;
        glow.color = color;
    }
}
