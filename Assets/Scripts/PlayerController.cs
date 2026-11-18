using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 7f;
    public float acceleration = 80f;
    public float jumpForce = 15f;
    public float jumpCutMultiplier = 0.5f;
    public float fallGravityMultiplier = 1.6f;
    public float maxFallSpeed = 20f;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;
    public float dashSpeed = 18f;
    public float dashTime = 0.2f;
    public float dashCooldown = 0.6f;
    public Vector2 knockback = new Vector2(6f, 6f);
    public float hurtTime = 0.2f;
    public Transform visual;
    public Animator animator;
    public LayerMask groundLayers;

    [HideInInspector] public int facing = 1;
    [HideInInspector] public bool isGrounded;
    [HideInInspector] public bool isDashing;

    Rigidbody2D rb;
    Health health;
    InputAction moveAction;
    InputAction lookAction;
    InputAction jumpAction;
    InputAction dashAction;
    float gravity;
    float coyoteTimer;
    float jumpBufferTimer;
    float dashCooldownTimer;
    float hurtTimer;
    float actionTimer;
    float lastFallSpeed;
    bool canAirDash = true;
    Vector2 squash = Vector2.one;
    string currentAnimation;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        gravity = rb.gravityScale;

        moveAction = InputSystem.actions.FindAction("Move");
        lookAction = InputSystem.actions.FindAction("Look");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Dash");
    }

    void OnEnable()
    {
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
            jumpBufferTimer = jumpBufferTime;

        if (jumpAction.WasReleasedThisFrame() && rb.linearVelocity.y > 0f && !isDashing)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);

        if (dashAction.WasPressedThisFrame() && CanAct() && dashCooldownTimer <= 0f && (isGrounded || canAirDash))
            StartCoroutine(Dash());

        squash = Vector2.MoveTowards(squash, Vector2.one, 3f * Time.deltaTime);
        visual.localScale = new Vector3(squash.x * facing, squash.y, 1f);

        if (actionTimer <= 0f)
            PlayAnimation(GetAnimation());
    }

    void FixedUpdate()
    {
        bool wasGrounded = isGrounded;
        isGrounded = Physics2D.OverlapBox(rb.position, new Vector2(0.5f, 0.1f), 0f, groundLayers);
        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            canAirDash = true;
            if (!wasGrounded && lastFallSpeed < -6f)
                squash = new Vector2(1.25f, 0.8f);
        }

        if (isDashing)
            return;

        Vector2 velocity = rb.linearVelocity;
        if (CanAct())
        {
            float input = moveAction.ReadValue<float>();
            velocity.x = Mathf.MoveTowards(velocity.x, input * moveSpeed, acceleration * Time.fixedDeltaTime);
            if (input > 0.1f) facing = 1;
            if (input < -0.1f) facing = -1;

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                velocity.y = jumpForce;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                squash = new Vector2(0.75f, 1.25f);
            }
        }

        if (velocity.y < -maxFallSpeed)
            velocity.y = -maxFallSpeed;

        rb.linearVelocity = velocity;
        rb.gravityScale = velocity.y < 0f ? gravity * fallGravityMultiplier : gravity;
        lastFallSpeed = velocity.y;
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
        currentAnimation = "";
        PlayAnimation(animationName);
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

    void TakeHit(int amount, Vector2 source)
    {
        float direction = transform.position.x > source.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(direction * knockback.x, knockback.y);
        hurtTimer = hurtTime;
        actionTimer = 0f;
        GameEvents.OnCameraShake?.Invoke(0.25f, 0.15f);
    }

    void UpdateHealth()
    {
        GameEvents.OnPlayerHealthChanged?.Invoke(health.currentHealth, health.maxHealth);
    }

    void Die()
    {
        GameEvents.OnPlayerDied?.Invoke();
        PlayAnimation("Hurt");
        StartCoroutine(Restart());
    }

    IEnumerator Restart()
    {
        yield return new WaitForSeconds(1f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
