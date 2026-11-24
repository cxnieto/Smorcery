using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMagic : MonoBehaviour
{
    public MagicBolt boltPrefab;
    public MarshmallowGlow glow;
    public Vector2 castOffset = new Vector2(0.55f, 0.45f);
    public float maxHeat = 90f;
    public float heatPerHit = 15f;
    public float castCost = 30f;
    public float castTime = 0.35f;
    public float castDelay = 0.14f;
    public int baseDamage = 2;
    public int maxBurn = 3;
    public float burnCoolTime = 8f;
    public float chargeRate = 30f;

    [HideInInspector] public float heat;
    [HideInInspector] public int burn;

    PlayerController player;
    PlayerBody body;
    Health health;
    InputAction magicAction;
    InputAction chargeAction;
    float castTimer;
    float coolTimer;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        body = GetComponent<PlayerBody>();
        health = GetComponent<Health>();
        magicAction = InputSystem.actions.FindAction("Magic");
        chargeAction = InputSystem.actions.FindAction("Charge");
    }

    void Start()
    {
        UpdateHeat();
        UpdateBurn();
    }

    void Update()
    {
        castTimer -= Time.deltaTime;

        if (burn > 0)
        {
            coolTimer -= Time.deltaTime;
            if (coolTimer <= 0f)
            {
                burn--;
                coolTimer = burnCoolTime;
                UpdateBurn();
            }
        }

        bool canCharge = chargeAction.IsPressed() && body.IsWhole && (player.isGrounded || player.isCharging) && player.CanAct() && castTimer <= 0f;
        if (canCharge && heat < maxHeat)
        {
            heat = Mathf.Min(heat + chargeRate * Time.deltaTime, maxHeat);
            UpdateHeat();
        }
        player.isCharging = canCharge;

        if (magicAction.WasPressedThisFrame() && castTimer <= 0f && heat >= castCost && player.CanAct())
            StartCoroutine(Cast());
    }

    public void StopCharging()
    {
        player.isCharging = false;
    }

    public void SetState(float newHeat, int newBurn)
    {
        heat = Mathf.Clamp(newHeat, 0f, maxHeat);
        burn = Mathf.Clamp(newBurn, 0, maxBurn);
        coolTimer = burnCoolTime;
        UpdateHeat();
        UpdateBurn();
    }

    IEnumerator Cast()
    {
        castTimer = castTime;
        heat -= castCost;
        UpdateHeat();

        if (burn > 0)
            health.LoseHealth(1);
        if (burn < maxBurn)
            burn++;
        coolTimer = burnCoolTime;
        UpdateBurn();

        int damage = baseDamage + burn - 1;
        float size = 1f + (burn - 1) * 0.25f;
        int direction = player.facing;

        player.PlayAction("Cast", castTime);
        glow.Flash();
        yield return new WaitForSeconds(castDelay);

        Vector3 position = transform.position + new Vector3(castOffset.x * direction, castOffset.y, 0f);
        MagicBolt bolt = Instantiate(boltPrefab, position, Quaternion.identity);
        AudioManager.Play(Sfx.Fire);
        bolt.Launch(direction, damage, size);
        GameEvents.OnCameraShake?.Invoke(0.08f + burn * 0.04f, 0.1f);
    }

    public void AddHeat()
    {
        heat = Mathf.Min(heat + heatPerHit, maxHeat);
        UpdateHeat();
    }

    public void ResetBurn()
    {
        burn = 0;
        UpdateBurn();
    }

    void UpdateHeat()
    {
        glow.SetCharge(heat / maxHeat);
        GameEvents.OnHeatChanged?.Invoke(heat, maxHeat);
    }

    void UpdateBurn()
    {
        GameEvents.OnBurnChanged?.Invoke(burn, maxBurn);
    }
}
