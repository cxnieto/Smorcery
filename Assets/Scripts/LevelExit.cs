using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class LevelExit : MonoBehaviour
{
    public LevelExit destination;
    public Transform zone;
    public Vector2 exitOffset = new Vector2(1.5f, 0f);
    [TextArea] public string message = "{Interact} para cruzar el portal";
    [TextArea] public string lockedMessage = "Portal sin pareja: encuentra el otro portal a pie";
    public Transform core;
    public SpriteRenderer coreRenderer;
    public SpriteRenderer runes;
    public SpriteRenderer glow;
    public ParticleSystem motes;
    public ParticleSystem swirl;
    public ParticleSystem sparks;
    public ParticleSystem burst;
    public Color offColor = new Color(0.25f, 0.2f, 0.35f, 1f);
    public Color onColor = new Color(0.45f, 0.85f, 1f, 1f);
    public float offSpin = 15f;
    public float onSpin = 220f;
    public float openSpeed = 1.5f;

    bool open;
    bool used;
    bool crossing;
    bool playerInside;
    float power;
    InputAction interactAction;
    string text;

    bool Linked => destination != null && SaveSystem.IsPortalDiscovered(destination.Id);

    public string Id => SceneManager.GetActiveScene().name + "/" + name;

    void Awake()
    {
        interactAction = InputSystem.actions.FindAction("Interact");
        text = message.Replace("{Interact}", interactAction.GetBindingDisplayString());
    }

    void OnEnable()
    {
        GameEvents.OnEnemyKilled += OnEnemyKilled;
        GameEvents.OnEnemySpawned += OnEnemySpawned;
    }

    void OnDisable()
    {
        GameEvents.OnEnemyKilled -= OnEnemyKilled;
        GameEvents.OnEnemySpawned -= OnEnemySpawned;
    }

    void Start()
    {
        used = SaveSystem.IsPortalUsed(Id);

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null && SaveSystem.GetScene() == SceneManager.GetActiveScene().name && SaveSystem.GetEntry() == Id)
            Receive(player.transform);

        if (used || AliveEnemies() == 0)
        {
            Open(false);
            power = 1f;
        }
        else
            motes.Play();
    }

    void OnEnemyKilled(GameObject enemy)
    {
        if (!open && AliveEnemies() == 0)
            Open(true);
    }

    void OnEnemySpawned(GameObject enemy)
    {
        if (open && !used && zone != null && enemy.transform.IsChildOf(zone))
            Close();
    }

    int AliveEnemies()
    {
        if (zone == null)
            return 0;

        int count = 0;
        foreach (Health health in zone.GetComponentsInChildren<Health>())
            if (!health.IsDead())
                count++;
        return count;
    }

    void Open(bool announce)
    {
        open = true;
        motes.Stop();
        swirl.Play();
        sparks.Play();
        if (playerInside)
            GameEvents.OnHint?.Invoke(Linked ? text : lockedMessage);
        if (announce)
        {
            burst.Play();
            GameEvents.OnCameraShake?.Invoke(0.2f, 0.3f);
        }
    }

    void Close()
    {
        open = false;
        swirl.Stop();
        sparks.Stop();
        motes.Play();
        if (playerInside)
            GameEvents.OnHint?.Invoke("");
    }

    void Receive(Transform player)
    {
        Vector2 position = (Vector2)transform.position + exitOffset;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        body.position = position;
        body.linearVelocity = Vector2.zero;
        player.position = position;
        burst.Play();
        GameEvents.OnCameraShake?.Invoke(0.15f, 0.2f);
    }

    void Update()
    {
        power = Mathf.MoveTowards(power, open ? 1f : 0f, Time.deltaTime * openSpeed);
        float pulse = open ? 0.85f + 0.15f * Mathf.Sin(Time.time * 4f) : 1f;

        core.Rotate(0f, 0f, -Mathf.Lerp(offSpin, onSpin, power) * Time.deltaTime);
        core.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f + 0.04f * (pulse - 0.85f) / 0.3f, power);
        coreRenderer.color = Color.Lerp(offColor, onColor, power);

        Color runeColor = Color.Lerp(offColor, onColor, power);
        runeColor.a = Mathf.Lerp(0.35f, 1f, power);
        runes.color = runeColor;

        Color glowColor = onColor;
        glowColor.a = power * 0.8f * pulse;
        glow.color = glowColor;

        if (open && playerInside && !crossing && Linked && !PauseMenu.isPaused && interactAction.WasPressedThisFrame())
            Cross();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerController>() == null)
            return;

        playerInside = true;
        SaveSystem.MarkPortalDiscovered(Id);
        if (open)
            GameEvents.OnHint?.Invoke(Linked ? text : lockedMessage);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerController>() == null)
            return;

        playerInside = false;
        GameEvents.OnHint?.Invoke("");
    }

    void Cross()
    {
        crossing = true;
        used = true;
        SaveSystem.MarkPortalUsed(Id);
        SaveSystem.MarkPortalUsed(destination.Id);
        SaveSystem.MarkPortalDiscovered(destination.Id);
        SaveSystem.SaveEntry(SceneManager.GetActiveScene().name, destination.Id);
        burst.Play();
        AudioManager.Play(Sfx.Portal);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
