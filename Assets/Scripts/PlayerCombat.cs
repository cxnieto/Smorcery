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

    PlayerController player;
    PlayerMagic magic;
    InputAction attackAction;
    float attackTimer;
    bool hitStopping;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        magic = GetComponent<PlayerMagic>();
        attackAction = InputSystem.actions.FindAction("Attack");

        swordSide.OnHit += OnSwordHit;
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
        if (!attackAction.WasPressedThisFrame() || attackTimer > 0f || !player.CanAct())
            return;

        attackTimer = attackCooldown;
        float look = player.GetLook();

        if (look > 0.5f)
            StartCoroutine(Swing(swordUp, "AttackUp"));
        else if (look < -0.5f && !player.isGrounded)
            StartCoroutine(Swing(swordDown, "AttackDown"));
        else
            StartCoroutine(Swing(swordSide, "AttackSide"));
    }

    IEnumerator Swing(Hitbox sword, string animationName)
    {
        player.PlayAction(animationName, attackCooldown);
        swordPivot.localScale = new Vector3(player.facing, 1f, 1f);
        sword.gameObject.SetActive(true);
        yield return new WaitForSeconds(attackTime);
        sword.gameObject.SetActive(false);
    }

    void OnSwordHit(Health enemy)
    {
        GameEvents.OnCameraShake?.Invoke(0.1f, 0.08f);
        if (magic != null)
            magic.AddHeat();
        if (!hitStopping && !PauseMenu.isPaused)
            StartCoroutine(HitStop());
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
