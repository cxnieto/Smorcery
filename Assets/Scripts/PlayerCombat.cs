using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    public Transform swordPivot;
    public Hitbox swordSide;
    public Hitbox swordUp;
    public Hitbox swordDown;
    public float attackCooldown = 0.3f;
    public float attackTime = 0.1f;
    public float pogoForce = 12f;
    public float hitStopTime = 0.05f;
    public float attackBufferTime = 0.15f;
    public float recoilSpeed = 5f;
    public float lungeSpeed = 9f;

    PlayerController player;
    PlayerMagic magic;
    InputAction attackAction;
    float attackTimer;
    float bufferTimer;
    bool hitStopping;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        magic = GetComponent<PlayerMagic>();
        attackAction = InputSystem.actions.FindAction("Attack");

        swordSide.OnHit += OnSideHit;
        swordUp.OnHit += OnSwordHit;
        swordDown.OnHit += OnDownHit;

        swordSide.gameObject.SetActive(false);
        swordUp.gameObject.SetActive(false);
        swordDown.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        hitStopping = false;
        Time.timeScale = 1f;
    }

    void Update()
    {
        attackTimer -= Time.deltaTime;
        bufferTimer -= Time.deltaTime;
        if (attackAction.WasPressedThisFrame())
            bufferTimer = attackBufferTime;
        if (bufferTimer <= 0f || attackTimer > 0f || !player.CanAct())
            return;

        bufferTimer = 0f;
        attackTimer = attackCooldown;
        float look = player.GetLook();

        if (look > 0.5f)
            StartCoroutine(Swing(swordUp, "AttackUp"));
        else if (look < -0.5f && !player.isGrounded)
            StartCoroutine(Swing(swordDown, "AttackDown"));
        else
        {
            if (player.isGrounded)
                player.Recoil(player.facing * lungeSpeed);
            StartCoroutine(Swing(swordSide, "AttackSide"));
        }
    }

    IEnumerator Swing(Hitbox sword, string animationName)
    {
        player.PlayAction(animationName, attackCooldown);
        AudioManager.Play(Sfx.Sword);
        swordPivot.localScale = new Vector3(player.facing, 1f, 1f);
        sword.gameObject.SetActive(true);
        yield return new WaitForSeconds(attackTime);
        sword.gameObject.SetActive(false);
    }

    void OnSwordHit(Health enemy)
    {
        GameEvents.OnCameraShake?.Invoke(0.1f, 0.08f);
        AudioManager.Play(Sfx.Hit);
        GameEvents.OnPlayerDealtDamage?.Invoke(swordSide.damage);
        if (magic != null)
            magic.AddHeat();
        if (!hitStopping && !PauseMenu.isPaused)
            StartCoroutine(HitStop());
    }

    void OnSideHit(Health enemy)
    {
        player.Recoil(-player.facing * recoilSpeed);
        OnSwordHit(enemy);
    }

    void OnDownHit(Health enemy)
    {
        player.Bounce(pogoForce);
        OnSwordHit(enemy);
    }

    IEnumerator HitStop()
    {
        hitStopping = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(hitStopTime);
        if (!PauseMenu.isPaused)
            Time.timeScale = 1f;
        hitStopping = false;
    }
}
