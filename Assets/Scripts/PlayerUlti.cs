using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerUlti : MonoBehaviour
{
    public CookieBlast cookiePrefab;
    public Vector2 castOffset = new Vector2(0.9f, 0.9f);
    public int damageToFill = 20;
    public float castTime = 0.35f;

    PlayerController player;
    InputAction ultiAction;
    int charge;

    public int Charge => charge;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        ultiAction = InputSystem.actions.FindAction("Ulti");
    }

    void OnEnable()
    {
        GameEvents.OnPlayerDealtDamage += AddCharge;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerDealtDamage -= AddCharge;
    }

    void Start()
    {
        UpdateCharge();
    }

    void Update()
    {
        if (ultiAction.WasPressedThisFrame() && charge >= damageToFill && player.CanAct())
            Launch();
    }

    void AddCharge(int amount)
    {
        charge = Mathf.Min(charge + amount, damageToFill);
        UpdateCharge();
    }

    public void SetCharge(int value)
    {
        charge = Mathf.Clamp(value, 0, damageToFill);
        UpdateCharge();
    }

    void Launch()
    {
        charge = 0;
        UpdateCharge();
        player.PlayAction("Cast", castTime);
        AudioManager.Play(Sfx.Ulti);
        Vector3 position = transform.position + new Vector3(castOffset.x * player.facing, castOffset.y, 0f);
        Instantiate(cookiePrefab, position, Quaternion.identity).Launch(player.facing);
        GameEvents.OnCameraShake?.Invoke(0.45f, 0.4f);
    }

    void UpdateCharge()
    {
        GameEvents.OnUltChanged?.Invoke(charge, damageToFill);
    }
}
