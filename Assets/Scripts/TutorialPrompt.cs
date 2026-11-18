using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialPrompt : MonoBehaviour
{
    [TextArea] public string message = "{Jump} para saltar";

    string text;

    void Start()
    {
        text = message;
        foreach (InputAction action in InputSystem.actions)
            text = text.Replace("{" + action.name + "}", action.GetBindingDisplayString());
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.isTrigger && other.GetComponentInParent<PlayerController>() != null)
            GameEvents.OnHint?.Invoke(text);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.isTrigger && other.GetComponentInParent<PlayerController>() != null)
            GameEvents.OnHint?.Invoke("");
    }
}
