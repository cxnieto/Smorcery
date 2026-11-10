using UnityEngine;

public class MarshmallowGlow : MonoBehaviour
{
    [Range(0f, 1f)] public float charge;
    public float pulseSpeed = 6f;

    SpriteRenderer aura;
    SpriteRenderer runes;
    float flashTimer;

    void Awake()
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.name == "aura") aura = sr;
            if (sr.name == "runes") runes = sr;
        }
    }

    public void SetCharge(float value)
    {
        charge = Mathf.Clamp01(value);
    }

    public void Flash()
    {
        flashTimer = 0.2f;
    }

    void Update()
    {
        if (aura == null || runes == null)
            return;

        flashTimer -= Time.deltaTime;
        float pulse = 1f;
        if (charge >= 1f)
            pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * pulseSpeed);

        if (flashTimer > 0f)
        {
            SetAlpha(aura, 1f);
            SetAlpha(runes, 1f);
        }
        else
        {
            SetAlpha(aura, charge * pulse);
            SetAlpha(runes, charge);
        }
    }

    void SetAlpha(SpriteRenderer sr, float alpha)
    {
        Color color = sr.color;
        color.a = alpha;
        sr.color = color;
    }
}
