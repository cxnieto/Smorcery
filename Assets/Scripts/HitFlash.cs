using UnityEngine;

public class HitFlash : MonoBehaviour
{
    public Transform visual;
    public Color flashColor = new Color(1f, 0.3f, 0.3f);
    public float flashTime = 0.1f;

    Health health;
    SpriteRenderer[] renderers;
    Color[] colors;
    float flashTimer;

    void Awake()
    {
        health = GetComponent<Health>();
        renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
        colors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            colors[i] = renderers[i].color;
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
        bool flashing = flashTimer > 0f;
        bool hide = !flashing && !health.IsDead() && health.IsBlinking() && Time.time * 15f % 1f < 0.5f;

        for (int i = 0; i < renderers.Length; i++)
        {
            Color color = flashing ? flashColor : colors[i];
            color.a = renderers[i].color.a;
            renderers[i].color = color;
            renderers[i].enabled = !hide;
        }
    }
}
