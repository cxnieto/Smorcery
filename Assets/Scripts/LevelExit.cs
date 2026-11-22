using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelExit : MonoBehaviour
{
    public string nextScene;
    public string targetPortal;
    public LevelExit destination;
    public Vector2 exitOffset = new Vector2(1.5f, 0f);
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
    bool loading;
    bool waitForExit;
    float power;
    Collider2D area;
    Transform waitingPlayer;

    public string Id => SceneManager.GetActiveScene().name + "/" + name;

    void Awake()
    {
        area = GetComponent<Collider2D>();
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
            Receive(player.transform, false);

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
        if (open && !used)
            Close();
    }

    int AliveEnemies()
    {
        int count = 0;
        foreach (Health health in FindObjectsByType<Health>(FindObjectsSortMode.None))
            if (!health.IsDead() && health.GetComponent<PlayerController>() == null)
                count++;
        return count;
    }

    void Open(bool announce)
    {
        open = true;
        motes.Stop();
        swirl.Play();
        sparks.Play();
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
    }

    public void Receive(Transform player, bool announce)
    {
        Vector2 position = (Vector2)transform.position + exitOffset;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        body.position = position;
        body.linearVelocity = Vector2.zero;
        player.position = position;

        waitForExit = true;
        waitingPlayer = player;
        if (announce)
        {
            burst.Play();
            GameEvents.OnCameraShake?.Invoke(0.15f, 0.2f);
        }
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
    }

    void FixedUpdate()
    {
        if (waitForExit && !area.bounds.Contains(waitingPlayer.position))
            waitForExit = false;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!open || loading || waitForExit || other.isTrigger)
            return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
            return;

        used = true;
        SaveSystem.MarkPortalUsed(Id);
        GameEvents.OnPortalUsed?.Invoke(this);

        if (destination != null)
        {
            destination.used = true;
            SaveSystem.MarkPortalUsed(destination.Id);
            destination.Receive(player.transform, true);
            return;
        }

        if (nextScene == "")
            return;

        loading = true;
        SaveSystem.SaveEntry(nextScene, targetPortal == "" ? "" : nextScene + "/" + targetPortal);
        SceneManager.LoadScene(nextScene);
    }
}
