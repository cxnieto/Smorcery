using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelExit : MonoBehaviour
{
    public string nextScene;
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
    bool loading;
    float power;

    void OnEnable()
    {
        GameEvents.OnEnemyKilled += OnEnemyKilled;
    }

    void OnDisable()
    {
        GameEvents.OnEnemyKilled -= OnEnemyKilled;
    }

    void Start()
    {
        if (AliveEnemies() == 0)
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

    void OnTriggerStay2D(Collider2D other)
    {
        if (!open || loading || other.isTrigger || other.GetComponentInParent<PlayerController>() == null)
            return;

        loading = true;
        SaveSystem.Save(nextScene, "");
        SceneManager.LoadScene(nextScene);
    }
}
