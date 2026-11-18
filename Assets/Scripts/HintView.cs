using UnityEngine;
using UnityEngine.UI;

public class HintView : MonoBehaviour
{
    public Text hintText;
    public float fadeSpeed = 4f;

    float targetAlpha;

    void OnEnable()
    {
        GameEvents.OnHint += Show;
    }

    void OnDisable()
    {
        GameEvents.OnHint -= Show;
    }

    void Start()
    {
        SetAlpha(0f);
    }

    void Update()
    {
        SetAlpha(Mathf.MoveTowards(hintText.color.a, targetAlpha, fadeSpeed * Time.unscaledDeltaTime));
    }

    void Show(string text)
    {
        if (text != "")
            hintText.text = text;
        targetAlpha = text == "" ? 0f : 1f;
    }

    void SetAlpha(float alpha)
    {
        Color color = hintText.color;
        color.a = alpha;
        hintText.color = color;
    }
}
