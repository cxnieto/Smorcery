using UnityEngine;

public class HitFlash : MonoBehaviour
{
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    public Transform visual;
    public Color flashColor = new Color(1f, 0.3f, 0.3f);
    public float flashTime = 0.1f;
    public bool dissolveOnDeath;
    public float dissolveTime = 0.6f;

    Health health;
    SpriteRenderer[] renderers;
    MaterialPropertyBlock block;
    float flashTimer;
    float lastAmount = -1f;
    float dissolve;
    bool dying;

    void Awake()
    {
        health = GetComponent<Health>();
        renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        health.OnDamaged += Flash;
        health.OnDied += OnDied;
    }

    void OnDisable()
    {
        health.OnDamaged -= Flash;
        health.OnDied -= OnDied;
    }

    void Flash(float amount, Vector2 source)
    {
        flashTimer = flashTime;
    }

    void OnDied()
    {
        dying = dissolveOnDeath;
    }

    void LateUpdate()
    {
        flashTimer -= Time.deltaTime;
        bool dissolveChanged = false;
        if (dying && dissolve < 1f)
        {
            dissolve = Mathf.Min(1f, dissolve + Time.deltaTime / dissolveTime);
            dissolveChanged = true;
        }
        float amount = flashTimer > 0f ? 0.85f : 0f;
        bool hide = amount == 0f && !health.IsDead() && health.IsBlinking() && Time.time * 15f % 1f < 0.5f;

        foreach (SpriteRenderer sr in renderers)
        {
            sr.enabled = !hide;
            if (amount == lastAmount && !dissolveChanged)
                continue;
            sr.GetPropertyBlock(block);
            block.SetColor(FlashColorId, flashColor);
            block.SetFloat(FlashAmountId, amount);
            block.SetFloat(DissolveId, dissolve);
            sr.SetPropertyBlock(block);
        }
        lastAmount = amount;
    }
}
