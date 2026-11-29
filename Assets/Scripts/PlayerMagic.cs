using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMagic : MonoBehaviour
{
    public Projectile boltPrefab;
    public Projectile cookiePrefab;
    public MarshmallowGlow glow;
    public Vector2 castOffset = new Vector2(0.55f, 0.45f);
    public Vector2 ultOffset = new Vector2(0.9f, 0.9f);
    public float maxCharge = 90f;
    public float chargeRate = 30f;
    public float castCost = 30f;
    public float castTime = 0.35f;
    public float castDelay = 0.14f;
    public float ultDamageToFill = 20f;

    [HideInInspector] public float charge;
    [HideInInspector] public float ult;

    PlayerController player;
    PlayerBody body;
    InputAction magicAction;
    InputAction chargeAction;
    InputAction ultiAction;
    float castTimer;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        body = GetComponent<PlayerBody>();
        magicAction = InputSystem.actions.FindAction("Magic");
        chargeAction = InputSystem.actions.FindAction("Charge");
        ultiAction = InputSystem.actions.FindAction("Ulti");
    }

    void OnEnable()
    {
        GameEvents.OnPlayerDealtDamage += AddUlt;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerDealtDamage -= AddUlt;
    }

    void Start()
    {
        UpdateCharge();
        UpdateUlt();
    }

    void Update()
    {
        castTimer -= Time.deltaTime;

        bool charging = chargeAction.IsPressed() && body.IsWhole && (player.isGrounded || player.isCharging) && player.CanAct() && castTimer <= 0f;
        if (charging && charge < maxCharge)
        {
            charge = Mathf.Min(charge + chargeRate * Time.deltaTime, maxCharge);
            UpdateCharge();
        }
        player.isCharging = charging;

        if (magicAction.WasPressedThisFrame() && castTimer <= 0f && charge >= castCost && player.CanAct())
            StartCoroutine(Cast());

        if (ultiAction.WasPressedThisFrame() && ult >= ultDamageToFill && player.CanAct())
            Ult();
    }

    public void StopCharging()
    {
        player.isCharging = false;
    }

    public void SetState(float newCharge, float newUlt)
    {
        charge = Mathf.Clamp(newCharge, 0f, maxCharge);
        ult = Mathf.Clamp(newUlt, 0f, ultDamageToFill);
        UpdateCharge();
        UpdateUlt();
    }

    IEnumerator Cast()
    {
        castTimer = castTime;
        charge -= castCost;
        UpdateCharge();

        int direction = player.facing;
        player.PlayAction("Cast", castTime);
        glow.Flash();
        yield return new WaitForSeconds(castDelay);

        Instantiate(boltPrefab, SpawnPoint(castOffset, direction), Quaternion.identity).Launch(direction);
        AudioManager.Play(Sfx.Fire);
        GameEvents.OnCameraShake?.Invoke(0.08f, 0.1f);
    }

    void Ult()
    {
        ult = 0f;
        UpdateUlt();
        player.PlayAction("Cast", castTime);
        AudioManager.Play(Sfx.Ulti);
        Instantiate(cookiePrefab, SpawnPoint(ultOffset, player.facing), Quaternion.identity).Launch(player.facing);
        GameEvents.OnCameraShake?.Invoke(0.45f, 0.4f);
    }

    Vector3 SpawnPoint(Vector2 offset, int direction)
    {
        return transform.position + new Vector3(offset.x * direction, offset.y, 0f);
    }

    void AddUlt(float amount)
    {
        ult = Mathf.Min(ult + amount, ultDamageToFill);
        UpdateUlt();
    }

    void UpdateCharge()
    {
        glow.SetCharge(charge / maxCharge);
        GameEvents.OnChargeChanged?.Invoke(charge, maxCharge);
    }

    void UpdateUlt()
    {
        GameEvents.OnUltChanged?.Invoke(ult, ultDamageToFill);
    }
}
