using UnityEngine;

public class HitFlash : MonoBehaviour
{
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

    public Transform visual;
    public Color flashColor = new Color(1f, 0.3f, 0.3f);
    public float flashTime = 0.1f;

    Health health;
    SpriteRenderer[] renderers;
    MaterialPropertyBlock block;
    float flashTimer;
    float lastAmount = -1f;

    void Awake()
    {
        health = GetComponent<Health>();
        renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        health.OnDamaged += Flash;
    }

    void OnDisable()
    {
        health.OnDamaged -= Flash;
    }

    void Flash(int amount, Vector2 source)
    {
        flashTimer = flashTime;
    }

    void LateUpdate()
    {
        flashTimer -= Time.deltaTime;
        float amount = flashTimer > 0f ? 0.85f : 0f;
        bool hide = amount == 0f && !health.IsDead() && health.IsBlinking() && Time.time * 15f % 1f < 0.5f;

        foreach (SpriteRenderer sr in renderers)
        {
            sr.enabled = !hide;
            if (amount == lastAmount)
                continue;
            sr.GetPropertyBlock(block);
            block.SetColor(FlashColorId, flashColor);
            block.SetFloat(FlashAmountId, amount);
            sr.SetPropertyBlock(block);
        }
        lastAmount = amount;
    }
}
