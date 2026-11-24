using UnityEngine;

public class ChargeAura : MonoBehaviour
{
    public PlayerController player;
    public PlayerMagic magic;
    public SpriteRenderer flamesBack;
    public SpriteRenderer flamesFront;
    public SpriteRenderer glow;
    public float spinSpeed = 220f;
    public float fadeSpeed = 6f;

    float alpha;

    void LateUpdate()
    {
        alpha = Mathf.MoveTowards(alpha, player.isCharging ? 1f : 0f, fadeSpeed * Time.deltaTime);
        float charge = magic.heat / magic.maxHeat;
        float flicker = 1f + 0.07f * Mathf.Sin(Time.time * 23f) + 0.05f * Mathf.Sin(Time.time * 37f);
        float size = (0.75f + 0.45f * charge) * flicker * Mathf.Lerp(0.6f, 1f, alpha);

        flamesBack.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        flamesFront.transform.Rotate(0f, 0f, -spinSpeed * 1.3f * Time.deltaTime);
        flamesBack.transform.localScale = Vector3.one * size;
        flamesFront.transform.localScale = Vector3.one * size * 0.92f;
        glow.transform.localScale = Vector3.one * size * (1.1f + 0.1f * Mathf.Sin(Time.time * 9f));

        SetAlpha(flamesBack, alpha);
        SetAlpha(flamesFront, alpha * 0.55f);
        SetAlpha(glow, alpha * (0.5f + 0.4f * charge));
    }

    static void SetAlpha(SpriteRenderer sr, float value)
    {
        Color color = sr.color;
        color.a = value;
        sr.color = color;
    }
}
