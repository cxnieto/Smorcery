using UnityEngine;
using UnityEngine.UI;

public class HudView : MonoBehaviour
{
    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;
    public Image[] heatFills;
    public Image[] burnPips;
    public Color burnOn = Color.white;
    public Color burnOff = new Color(0.2f, 0.2f, 0.2f, 0.5f);
    public Image ultFill;
    public GameObject ultReady;
    public Text savedText;
    public float savedTime = 2f;

    float savedTimer;

    void OnEnable()
    {
        GameEvents.OnPlayerHealthChanged += ShowHealth;
        GameEvents.OnHeatChanged += ShowHeat;
        GameEvents.OnBurnChanged += ShowBurn;
        GameEvents.OnGameSaved += ShowSaved;
        GameEvents.OnUltChanged += ShowUlt;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerHealthChanged -= ShowHealth;
        GameEvents.OnHeatChanged -= ShowHeat;
        GameEvents.OnBurnChanged -= ShowBurn;
        GameEvents.OnGameSaved -= ShowSaved;
        GameEvents.OnUltChanged -= ShowUlt;
    }

    void Start()
    {
        SetSavedAlpha(0f);
    }

    void Update()
    {
        if (savedTimer > 0f)
        {
            savedTimer -= Time.unscaledDeltaTime;
            SetSavedAlpha(Mathf.Clamp01(savedTimer / 0.5f));
        }
    }

    void ShowHealth(int current, int max)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].gameObject.SetActive(i < max);
            if (i < current)
                hearts[i].sprite = heartFull;
            else
                hearts[i].sprite = heartEmpty;
        }
    }

    void ShowHeat(float heat, float max)
    {
        float perFill = max / heatFills.Length;
        for (int i = 0; i < heatFills.Length; i++)
            heatFills[i].fillAmount = Mathf.Clamp01((heat - i * perFill) / perFill);
    }

    void ShowBurn(int burn, int max)
    {
        for (int i = 0; i < burnPips.Length; i++)
        {
            if (i < burn)
                burnPips[i].color = burnOn;
            else
                burnPips[i].color = burnOff;
        }
    }

    void ShowUlt(float charge, float max)
    {
        ultFill.fillAmount = charge / max;
        ultReady.SetActive(charge >= max);
    }

    void ShowSaved()
    {
        savedTimer = savedTime;
    }

    void SetSavedAlpha(float alpha)
    {
        Color color = savedText.color;
        color.a = alpha;
        savedText.color = color;
    }
}
