using UnityEngine;

public class ChargeAura : MonoBehaviour
{
    public PlayerController player;
    public PlayerMagic magic;
    public SpriteRenderer ringBack;
    public SpriteRenderer ringFront;
    public SpriteRenderer glow;
    public float spinSpeed = 220f;
    public float fadeSpeed = 6f;

    float alpha;

    void LateUpdate()
    {
        alpha = Mathf.MoveTowards(alpha, player.isCharging ? 1f : 0f, fadeSpeed * Time.deltaTime);
        float charge = magic.charge / magic.maxCharge;
        float bob = 1f + 0.04f * Mathf.Sin(Time.time * 5f);
        float size = (0.75f + 0.45f * charge) * bob * Mathf.Lerp(0.6f, 1f, alpha);

        ringBack.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        ringFront.transform.Rotate(0f, 0f, -spinSpeed * 1.3f * Time.deltaTime);
        ringBack.transform.localScale = Vector3.one * size;
        ringFront.transform.localScale = Vector3.one * size * 0.8f;
        glow.transform.localScale = Vector3.one * size * (1.1f + 0.1f * Mathf.Sin(Time.time * 9f));

        SetAlpha(ringBack, alpha);
        SetAlpha(ringFront, alpha * 0.55f);
        SetAlpha(glow, alpha * (0.5f + 0.4f * charge));
    }

    static void SetAlpha(SpriteRenderer sr, float value)
    {
        Color color = sr.color;
        color.a = value;
        sr.color = color;
    }
}
