using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ControlsMenu : MonoBehaviour
{
    public Button template;
    public RectTransform box;
    public Sprite windowSprite;
    public float step = 110f;

    static readonly (string label, string action, string part)[] rows =
    {
        ("Izquierda", "Move", "Negative"),
        ("Derecha", "Move", "Positive"),
        ("Arriba", "Look", "Positive"),
        ("Abajo", "Look", "Negative"),
        ("Saltar", "Jump", null),
        ("Dash", "Dash", null),
        ("Espada", "Attack", null),
        ("Malva", "Magic", null),
        ("Cargar", "Charge", null),
        ("Ulti", "Ulti", null),
        ("Interactuar", "Interact", null),
        ("Mapa", "Map", null),
    };

    static string FilePath => Path.Combine(Application.persistentDataPath, "controls.json");

    GameObject panel;
    Text[] keyTexts;
    bool[] wasEnabled;
    InputActionRebindingExtensions.RebindingOperation operation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void LoadBindings()
    {
        InputSystem.actions.RemoveAllBindingOverrides();
        if (!File.Exists(FilePath))
            return;

        try
        {
            InputSystem.actions.LoadBindingOverridesFromJson(File.ReadAllText(FilePath));
        }
        catch (ArgumentException)
        {
            InputSystem.actions.RemoveAllBindingOverrides();
        }
    }

    void Awake()
    {
        Button open = CloneButton(template.transform.parent, "Controles", Open);
        RectTransform openRect = (RectTransform)open.transform;
        RectTransform templateRect = (RectTransform)template.transform;
        openRect.anchoredPosition = templateRect.anchoredPosition;
        templateRect.anchoredPosition -= Vector2.up * step;

        if (box != null)
        {
            box.sizeDelta += Vector2.up * step;
            foreach (RectTransform child in box)
                if (child.anchorMin.y == 0.5f)
                    child.anchoredPosition += Vector2.up * step * 0.5f;
        }

        BuildPanel();
    }

    void BuildPanel()
    {
        panel = new GameObject("ControlsPanel", typeof(RectTransform), typeof(Image));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(transform.parent, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        Image window = new GameObject("Window", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        window.sprite = windowSprite;
        window.type = Image.Type.Sliced;
        Place(window.rectTransform, panelRect, Vector2.zero, new Vector2(1040f, 680f));

        CreateText("Title", window.transform, "Controles", 56, new Vector2(0f, 280f), new Vector2(900f, 70f), TextAnchor.MiddleCenter);
        CreateText("Help", window.transform, "Haz clic en una tecla y pulsa la nueva. Esc cancela.", 26, new Vector2(0f, 228f), new Vector2(900f, 40f), TextAnchor.MiddleCenter);

        keyTexts = new Text[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            int row = i;
            float x = i < 6 ? -260f : 260f;
            float y = 160f - (i % 6) * 66f;
            CreateText(rows[i].label, window.transform, rows[i].label, 32, new Vector2(x - 120f, y), new Vector2(220f, 56f), TextAnchor.MiddleLeft);
            Button key = CloneButton(window.transform, "", () => StartRebind(row));
            Place((RectTransform)key.transform, window.transform, new Vector2(x + 120f, y), new Vector2(220f, 56f));
            keyTexts[i] = key.GetComponentInChildren<Text>();
            keyTexts[i].fontSize = 30;
        }

        Button reset = CloneButton(window.transform, "Restablecer", ResetBindings);
        Place((RectTransform)reset.transform, window.transform, new Vector2(-220f, -265f), new Vector2(380f, 80f));
        Button back = CloneButton(window.transform, "Volver", Close);
        Place((RectTransform)back.transform, window.transform, new Vector2(220f, -265f), new Vector2(380f, 80f));

        panel.SetActive(false);
    }

    Button CloneButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
    {
        Button button = Instantiate(template, parent);
        button.name = label == "" ? "Key" : label;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(onClick);
        button.GetComponentInChildren<Text>().text = label;
        return button;
    }

    void CreateText(string name, Transform parent, string value, int size, Vector2 position, Vector2 dimensions, TextAnchor anchor)
    {
        Text source = template.GetComponentInChildren<Text>();
        Text text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.font = source.font;
        text.color = source.color;
        text.fontSize = size;
        text.alignment = anchor;
        text.raycastTarget = false;
        text.text = value;
        Place(text.rectTransform, parent, position, dimensions);
    }

    static void Place(RectTransform rect, Transform parent, Vector2 position, Vector2 dimensions)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
    }

    static int BindingIndex(InputAction action, string part)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            if (part != null ? binding.isPartOfComposite && binding.name == part
                             : !binding.isComposite && !binding.isPartOfComposite && !binding.path.StartsWith("<Gamepad>"))
                return i;
        }
        return -1;
    }

    void Open()
    {
        panel.SetActive(true);
        Refresh();
    }

    void Close()
    {
        operation?.Cancel();
        if (panel != null)
            panel.SetActive(false);
    }

    void OnDisable()
    {
        Close();
    }

    void Refresh()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            InputAction action = InputSystem.actions.FindAction(rows[i].action);
            keyTexts[i].text = action.GetBindingDisplayString(BindingIndex(action, rows[i].part));
        }
    }

    void StartRebind(int row)
    {
        if (operation != null)
            return;

        InputAction action = InputSystem.actions.FindAction(rows[row].action);
        int index = BindingIndex(action, rows[row].part);
        string oldPath = action.bindings[index].effectivePath;
        InputActionMap map = action.actionMap;

        wasEnabled = new bool[map.actions.Count];
        for (int i = 0; i < map.actions.Count; i++)
            wasEnabled[i] = map.actions[i].enabled;
        map.Disable();
        keyTexts[row].text = "...";

        operation = action.PerformInteractiveRebinding(index)
            .WithControlsExcluding("<Gamepad>")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithControlsExcluding("<Mouse>/press")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(op => Finish(row, action, index, oldPath, true))
            .OnCancel(op => Finish(row, action, index, oldPath, false))
            .Start();
    }

    void Finish(int row, InputAction action, int index, string oldPath, bool completed)
    {
        operation.Dispose();
        operation = null;

        if (completed)
        {
            SwapDuplicate(row, action.bindings[index].effectivePath, oldPath);
            File.WriteAllText(FilePath, InputSystem.actions.SaveBindingOverridesAsJson());
        }

        InputActionMap map = action.actionMap;
        for (int i = 0; i < map.actions.Count; i++)
            if (wasEnabled[i])
                map.actions[i].Enable();

        if (panel != null)
            Refresh();
    }

    static void SwapDuplicate(int row, string newPath, string oldPath)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            if (i == row)
                continue;
            InputAction other = InputSystem.actions.FindAction(rows[i].action);
            int index = BindingIndex(other, rows[i].part);
            if (other.bindings[index].effectivePath == newPath)
                other.ApplyBindingOverride(index, oldPath);
        }
    }

    void ResetBindings()
    {
        if (operation != null)
            return;
        InputSystem.actions.RemoveAllBindingOverrides();
        if (File.Exists(FilePath))
            File.Delete(FilePath);
        Refresh();
    }
}
