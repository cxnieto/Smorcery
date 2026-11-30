using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HudView : MonoBehaviour
{
    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;
    public Image[] chargeFills;
    public Image ultFill;
    public GameObject ultReady;
    public Text savedText;
    public float savedTime = 2f;
    public Text hintText;
    public float hintFadeSpeed = 4f;
    public GameObject bossRoot;
    public Image bossFill;
    public Image bossDelayedFill;
    public Text bossName;
    public float bossDelaySpeed = 0.6f;

    float savedTimer;
    float hintAlpha;

    void OnEnable()
    {
        GameEvents.OnPlayerHealthChanged += ShowHealth;
        GameEvents.OnChargeChanged += ShowCharge;
        GameEvents.OnGameSaved += ShowSaved;
        GameEvents.OnUltChanged += ShowUlt;
        GameEvents.OnHint += ShowHint;
        GameEvents.OnBossHealthChanged += ShowBoss;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerHealthChanged -= ShowHealth;
        GameEvents.OnChargeChanged -= ShowCharge;
        GameEvents.OnGameSaved -= ShowSaved;
        GameEvents.OnUltChanged -= ShowUlt;
        GameEvents.OnHint -= ShowHint;
        GameEvents.OnBossHealthChanged -= ShowBoss;
    }

    void Start()
    {
        SetAlpha(savedText, 0f);
        SetAlpha(hintText, 0f);
        bossRoot.SetActive(false);
    }

    void Update()
    {
        if (savedTimer > 0f)
        {
            savedTimer -= Time.unscaledDeltaTime;
            SetAlpha(savedText, Mathf.Clamp01(savedTimer / 0.5f));
        }

        float hintTarget = PauseMenu.isPaused ? 0f : hintAlpha;
        SetAlpha(hintText, Mathf.MoveTowards(hintText.color.a, hintTarget, hintFadeSpeed * Time.unscaledDeltaTime));
        bossDelayedFill.fillAmount = Mathf.MoveTowards(bossDelayedFill.fillAmount, bossFill.fillAmount, bossDelaySpeed * Time.unscaledDeltaTime);
    }

    void ShowHealth(float current, float max)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].gameObject.SetActive(i < max);
            hearts[i].sprite = i < current ? heartFull : heartEmpty;
        }
    }

    void ShowCharge(float charge, float max)
    {
        float perFill = max / chargeFills.Length;
        for (int i = 0; i < chargeFills.Length; i++)
            chargeFills[i].fillAmount = Mathf.Clamp01((charge - i * perFill) / perFill);
    }

    void ShowUlt(float charge, float max)
    {
        ultFill.fillAmount = charge / max;
        ultReady.SetActive(charge >= max);
        if (charge >= max)
            ultReady.GetComponent<Text>().text = InputSystem.actions.FindAction("Ulti").GetBindingDisplayString();
    }

    void ShowSaved()
    {
        savedTimer = savedTime;
    }

    void ShowHint(string text)
    {
        if (text != "")
            hintText.text = text;
        hintAlpha = text == "" ? 0f : 1f;
    }

    void ShowBoss(string name, float current, float max)
    {
        bossRoot.SetActive(current > 0f);
        bossName.text = name;
        bossFill.fillAmount = current / max;
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
