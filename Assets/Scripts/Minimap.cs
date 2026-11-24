using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Minimap : MonoBehaviour
{
    public Transform target;
    public RectTransform panel;
    public RawImage view;
    public float margin = 60f;
    public float padding = 2f;
    public float openSize = 14f;
    public float minSize = 6f;
    public float zoomStep = 0.15f;

    Camera cam;
    InputActionMap playerMap;
    InputAction mapAction;
    RenderTexture smallTexture;
    RenderTexture bigTexture;
    float smallSize;
    int labelMask;
    Vector2 anchorMin, anchorMax, anchoredPosition, sizeDelta, pivot;
    Bounds bounds;
    float maxSize;
    float aspect;
    float viewHeight;
    bool open;

    void Awake()
    {
        cam = GetComponent<Camera>();
        playerMap = InputSystem.actions.FindActionMap("Player");
        mapAction = InputSystem.actions.FindAction("Map");
        smallTexture = cam.targetTexture;
        smallSize = cam.orthographicSize;
        labelMask = LayerMask.GetMask("MapLabel");
    }

    void Update()
    {
        if (mapAction.WasPressedThisFrame() && (open || !PauseMenu.isPaused))
        {
            if (open)
                Close();
            else
                Open();
        }
        else if (open)
            Navigate();
    }

    void Navigate()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0f)
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * (scroll > 0f ? 1f - zoomStep : 1f + zoomStep), minSize, maxSize);
        if (mouse.leftButton.isPressed)
            transform.position -= (Vector3)(mouse.delta.ReadValue() * (2f * cam.orthographicSize / viewHeight));
        Clamp();
    }

    void Clamp()
    {
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * aspect;
        Vector3 position = transform.position;
        position.x = halfWidth >= bounds.extents.x ? bounds.center.x : Mathf.Clamp(position.x, bounds.min.x + halfWidth, bounds.max.x - halfWidth);
        position.y = halfHeight >= bounds.extents.y ? bounds.center.y : Mathf.Clamp(position.y, bounds.min.y + halfHeight, bounds.max.y - halfHeight);
        transform.position = position;
    }

    void LateUpdate()
    {
        if (!open && target != null)
            transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
    }

    void Open()
    {
        open = true;
        anchorMin = panel.anchorMin;
        anchorMax = panel.anchorMax;
        anchoredPosition = panel.anchoredPosition;
        sizeDelta = panel.sizeDelta;
        pivot = panel.pivot;

        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(-margin * 2f, -margin * 2f);
        Canvas.ForceUpdateCanvases();

        float scale = panel.GetComponentInParent<Canvas>().scaleFactor;
        Vector2 size = view.rectTransform.rect.size * scale;
        if (bigTexture != null)
            bigTexture.Release();
        bigTexture = new RenderTexture(Mathf.Max(64, (int)size.x), Mathf.Max(64, (int)size.y), 16);
        cam.targetTexture = bigTexture;
        view.texture = bigTexture;
        cam.cullingMask |= labelMask;

        bounds = LevelBounds();
        bounds.Expand(padding * 2f);
        aspect = size.x / size.y;
        viewHeight = size.y;
        maxSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect);
        cam.orthographicSize = Mathf.Clamp(openSize, minSize, maxSize);
        if (target != null)
            transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
        Clamp();

        Time.timeScale = 0f;
        PauseMenu.isPaused = true;
        playerMap.Disable();
        mapAction.Enable();
    }

    void Close()
    {
        open = false;
        panel.anchorMin = anchorMin;
        panel.anchorMax = anchorMax;
        panel.pivot = pivot;
        panel.anchoredPosition = anchoredPosition;
        panel.sizeDelta = sizeDelta;

        cam.targetTexture = smallTexture;
        view.texture = smallTexture;
        cam.cullingMask &= ~labelMask;
        cam.orthographicSize = smallSize;

        Time.timeScale = 1f;
        PauseMenu.isPaused = false;
        playerMap.Enable();
    }

    Bounds LevelBounds()
    {
        int ground = LayerMask.NameToLayer("Ground");
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        bool first = true;
        foreach (Collider2D area in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (area.gameObject.layer != ground)
                continue;
            if (first)
                bounds = area.bounds;
            else
                bounds.Encapsulate(area.bounds);
            first = false;
        }
        return bounds;
    }

    void OnDestroy()
    {
        if (open)
        {
            Time.timeScale = 1f;
            PauseMenu.isPaused = false;
            playerMap.Enable();
        }
        if (bigTexture != null)
            bigTexture.Release();
    }
}
