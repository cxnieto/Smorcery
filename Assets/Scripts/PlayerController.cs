using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 7f;
    public float acceleration = 80f;
    public float jumpForce = 15f;
    public float doubleJumpForce = 13f;
    public float stepInterval = 0.28f;
    public float fallGravityMultiplier = 1.6f;
    public float maxFallSpeed = 20f;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;
    public float dashSpeed = 18f;
    public float dashTime = 0.2f;
    public float dashCooldown = 0.6f;
    public Vector2 knockback = new Vector2(6f, 6f);
    public float hurtTime = 0.2f;
    public float deathTime = 1.2f;
    public float hoverHeight = 0.7f;
    public float hoverSpeed = 6f;
    public Transform visual;
    public Animator animator;
    public LayerMask groundLayers;

    [HideInInspector] public int facing = 1;
    [HideInInspector] public bool isGrounded;
    [HideInInspector] public bool isDashing;
    [HideInInspector] public bool isCharging;

    Rigidbody2D rb;
    Health health;
    PlayerBody body;
    InputAction moveAction;
    InputAction lookAction;
    InputAction jumpAction;
    float stepTimer;
    InputAction dashAction;
    float gravity;
    float coyoteTimer;
    float jumpBufferTimer;
    float dashCooldownTimer;
    float hurtTimer;
    float actionTimer;
    float lastFallSpeed;
    bool canAirDash = true;
    bool canDoubleJump = true;
    bool doubleJumpQueued;
    bool hovering;
    float hoverY;
    Vector2 squash = Vector2.one;
    string currentAnimation;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        body = GetComponent<PlayerBody>();
        gravity = rb.gravityScale;

        moveAction = InputSystem.actions.FindAction("Move");
        lookAction = InputSystem.actions.FindAction("Look");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Dash");
    }

    void OnEnable()
    {
        InputSystem.actions.FindActionMap("Player").Enable();
        health.OnDamaged += TakeHit;
        health.OnChanged += UpdateHealth;
        health.OnDied += Die;
    }

    void OnDisable()
    {
        health.OnDamaged -= TakeHit;
        health.OnChanged -= UpdateHealth;
        health.OnDied -= Die;
    }

    void Start()
    {
        UpdateHealth();
    }

    void Update()
    {
        if (health.IsDead())
            return;

        coyoteTimer -= Time.deltaTime;
        jumpBufferTimer -= Time.deltaTime;
        dashCooldownTimer -= Time.deltaTime;
        hurtTimer -= Time.deltaTime;
        actionTimer -= Time.deltaTime;

        if (jumpAction.WasPressedThisFrame())
        {
            if (!isGrounded && coyoteTimer <= 0f && canDoubleJump && IsWhole() && CanAct())
                doubleJumpQueued = true;
            else
                jumpBufferTimer = jumpBufferTime;
        }

        if (dashAction.WasPressedThisFrame() && CanAct() && IsWhole() && dashCooldownTimer <= 0f && (isGrounded || canAirDash))
            StartCoroutine(Dash());

        squash = Vector2.MoveTowards(squash, Vector2.one, 3f * Time.deltaTime);
        visual.localScale = new Vector3(squash.x * facing, squash.y, 1f);

        if (actionTimer <= 0f)
            PlayAnimation(GetAnimation());
    }

    void FixedUpdate()
    {
        if (health.IsDead())
            return;

        bool wasGrounded = isGrounded;
        isGrounded = Physics2D.OverlapBox(rb.position, new Vector2(0.5f, 0.1f), 0f, groundLayers);
        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            canAirDash = true;
            canDoubleJump = true;
            if (!wasGrounded && lastFallSpeed < -6f)
                squash = new Vector2(1.25f, 0.8f);
            if (Mathf.Abs(rb.linearVelocity.x) > 0.5f && !isDashing)
            {
                stepTimer -= Time.fixedDeltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = stepInterval;
                    AudioManager.Play(Sfx.Step);
                }
            }
            else
                stepTimer = 0f;
        }

        if (isDashing)
            return;

        if (isCharging)
        {
            if (!hovering)
                hoverY = rb.position.y + hoverHeight;
            hovering = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(0f, (hoverY - rb.position.y) * hoverSpeed);
            lastFallSpeed = 0f;
            return;
        }
        hovering = false;

        Vector2 velocity = rb.linearVelocity;
        if (CanAct())
        {
            float input = isCharging ? 0f : moveAction.ReadValue<float>();
            velocity.x = Mathf.MoveTowards(velocity.x, input * moveSpeed, acceleration * Time.fixedDeltaTime);
            if (input > 0.1f) facing = 1;
            if (input < -0.1f) facing = -1;

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                velocity.y = jumpForce;
                AudioManager.Play(Sfx.Jump);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                squash = new Vector2(0.75f, 1.25f);
            }
            else if (doubleJumpQueued)
            {
                velocity.y = doubleJumpForce;
                AudioManager.Play(Sfx.Jump);
                jumpBufferTimer = 0f;
                canDoubleJump = false;
                squash = new Vector2(0.7f, 1.3f);
                body.Split();
            }
        }
        doubleJumpQueued = false;

        if (velocity.y < -maxFallSpeed)
            velocity.y = -maxFallSpeed;

        rb.linearVelocity = velocity;
        rb.gravityScale = velocity.y < 0f ? gravity * fallGravityMultiplier : gravity;
        lastFallSpeed = velocity.y;
    }

    bool IsWhole()
    {
        return body == null || body.IsWhole;
    }

    public bool CanAct()
    {
        return !isDashing && hurtTimer <= 0f && !health.IsDead();
    }

    public float GetLook()
    {
        return lookAction.ReadValue<float>();
    }

    public void Bounce(float force)
    {
        if (isDashing)
            return;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
        canAirDash = true;
        squash = new Vector2(0.8f, 1.2f);
    }

    public void Recoil(float speed)
    {
        if (isDashing)
            return;
        rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
    }

    public void PlayAction(string animationName, float duration)
    {
        actionTimer = duration;
        currentAnimation = animationName;
        if (animator != null)
            animator.Play(animationName, 0, 0f);
    }

    IEnumerator Dash()
    {
        isDashing = true;
        if (!isGrounded)
            canAirDash = false;
        dashCooldownTimer = dashTime + dashCooldown;

        float input = moveAction.ReadValue<float>();
        if (input > 0.1f) facing = 1;
        if (input < -0.1f) facing = -1;

        health.invulnerable = true;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(facing * dashSpeed, 0f);
        AudioManager.Play(Sfx.Dash);
        squash = new Vector2(1.3f, 0.75f);

        yield return new WaitForSeconds(dashTime);

        rb.linearVelocity = new Vector2(facing * moveSpeed, 0f);
        rb.gravityScale = gravity;
        health.invulnerable = false;
        isDashing = false;
    }

    string GetAnimation()
    {
        if (hurtTimer > 0f) return "Hurt";
        if (isDashing) return "Dash";
        if (isCharging) return "Meditate";
        if (!isGrounded)
        {
            if (rb.linearVelocity.y > 0f) return "Jump";
            return "Fall";
        }
        if (Mathf.Abs(rb.linearVelocity.x) > 0.5f) return "Run";
        return "Idle";
    }

    void PlayAnimation(string animationName)
    {
        if (animator == null || animationName == currentAnimation)
            return;
        currentAnimation = animationName;
        animator.CrossFadeInFixedTime(animationName, 0.05f);
    }

    void TakeHit(float amount, Vector2 source)
    {
        float direction = transform.position.x > source.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(direction * knockback.x, knockback.y);
        hurtTimer = hurtTime;
        actionTimer = 0f;
        AudioManager.Play(Sfx.Hurt);
        GameEvents.OnCameraShake?.Invoke(0.25f, 0.15f);
    }

    void UpdateHealth()
    {
        GameEvents.OnPlayerHealthChanged?.Invoke(health.currentHealth, health.maxHealth);
    }

    void Die()
    {
        StopAllCoroutines();
        isDashing = false;
        isCharging = false;
        health.invulnerable = false;
        GameEvents.OnPlayerDied?.Invoke();
        GameEvents.OnCameraShake?.Invoke(0.35f, 0.3f);
        StartCoroutine(DeathAnimation());
    }

    IEnumerator DeathAnimation()
    {
        if (animator != null)
            animator.Play("Death", 0, 0f);

        rb.gravityScale = gravity;
        rb.linearVelocity = new Vector2(-facing * 3f, 8f);

        SpriteRenderer[] renderers = visual.GetComponentsInChildren<SpriteRenderer>();
        float time = 0f;
        while (time < deathTime)
        {
            time += Time.deltaTime;
            float t = time / deathTime;
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 90f * facing, Mathf.Clamp01(t * 3f)));
            visual.localScale = new Vector3(facing, Mathf.Lerp(1f, 0.85f, t), 1f);
            foreach (SpriteRenderer sr in renderers)
            {
                Color color = sr.color;
                color.a = Mathf.Min(color.a, 1f - Mathf.Clamp01((t - 0.5f) * 2f));
                sr.color = color;
            }
            yield return null;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
