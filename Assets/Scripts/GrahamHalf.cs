using UnityEngine;
using UnityEngine.InputSystem;

public class GrahamHalf : MonoBehaviour
{
    [TextArea] public string message = "{Interact} para unir tu cuerpo";
    public LayerMask groundLayers;
    public float fallGravity = 30f;
    public float lostDepth = 30f;

    [HideInInspector] public PlayerBody owner;

    InputAction interactAction;
    string text;
    bool playerInside;
    float targetY;
    float fallSpeed;
    bool lost;

    void Awake()
    {
        interactAction = InputSystem.actions.FindAction("Interact");
        text = message.Replace("{Interact}", interactAction.GetBindingDisplayString());
    }

    void Start()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, lostDepth, groundLayers);
        lost = !hit;
        targetY = lost ? transform.position.y - lostDepth : hit.point.y;
    }

    void Update()
    {
        if (transform.position.y > targetY)
        {
            fallSpeed += fallGravity * Time.deltaTime;
            Vector3 position = transform.position;
            position.y = Mathf.Max(targetY, position.y - fallSpeed * Time.deltaTime);
            transform.position = position;
        }
        else if (lost)
            Destroy(gameObject);

        if (playerInside && owner != null && interactAction.WasPressedThisFrame())
            owner.Rejoin();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerBody>() == null)
            return;
        playerInside = true;
        GameEvents.OnHint?.Invoke(text);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerBody>() == null)
            return;
        playerInside = false;
        GameEvents.OnHint?.Invoke("");
    }
}
