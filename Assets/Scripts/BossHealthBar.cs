using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    public GameObject root;
    public Image fill;
    public Image delayedFill;
    public Text nameText;
    public float delaySpeed = 0.6f;

    void OnEnable()
    {
        GameEvents.OnBossHealthChanged += Show;
    }

    void OnDisable()
    {
        GameEvents.OnBossHealthChanged -= Show;
    }

    void Start()
    {
        root.SetActive(false);
    }

    void Update()
    {
        delayedFill.fillAmount = Mathf.MoveTowards(delayedFill.fillAmount, fill.fillAmount, delaySpeed * Time.unscaledDeltaTime);
    }

    void Show(string bossName, int current, int max)
    {
        root.SetActive(current > 0);
        nameText.text = bossName;
        fill.fillAmount = (float)current / max;
    }
}
