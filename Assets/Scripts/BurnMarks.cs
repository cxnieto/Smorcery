using UnityEngine;

public class BurnMarks : MonoBehaviour
{
    public SpriteRenderer lightBurn;
    public SpriteRenderer heavyBurn;
    public ParticleSystem smoke;
    public float smokePerLevel = 4f;
    public float fadeSpeed = 3f;

    float lightTarget;
    float heavyTarget;

    void OnEnable()
    {
        GameEvents.OnBurnChanged += Show;
    }

    void OnDisable()
    {
        GameEvents.OnBurnChanged -= Show;
    }

    void Show(int burn, int maxBurn)
    {
        lightTarget = Mathf.Clamp01(burn * 0.6f);
        heavyTarget = Mathf.Clamp01((burn - 1) * 0.55f);

        ParticleSystem.EmissionModule emission = smoke.emission;
        emission.rateOverTime = burn * smokePerLevel;
    }

    void Update()
    {
        SetAlpha(lightBurn, Mathf.MoveTowards(lightBurn.color.a, lightTarget, fadeSpeed * Time.deltaTime));
        SetAlpha(heavyBurn, Mathf.MoveTowards(heavyBurn.color.a, heavyTarget, fadeSpeed * Time.deltaTime));
    }

    void SetAlpha(SpriteRenderer sr, float alpha)
    {
        Color color = sr.color;
        color.a = alpha;
        sr.color = color;
    }
}
