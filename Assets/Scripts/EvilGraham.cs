using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EvilGraham : MonoBehaviour
{
    enum State { Sleep, Roar, Idle, Dash, Slash, Volley, Rain, Dead }

    public string bossName = "Graham Quemado";
    public string endingScene = "Ending";
    public float wakeRange = 10f;
    public float roarTime = 1.4f;
    public float idleTime = 0.9f;
    public float phaseTwoIdleTime = 0.45f;
    public float slashRange = 2.4f;
    public float slashWindup = 0.25f;
    public float slashActiveTime = 0.15f;
    public float slashTime = 0.6f;
    public float dashWindup = 0.45f;
    public float dashSpeed = 20f;
    public float dashTime = 0.45f;
    public int volleyCount = 3;
    public int phaseTwoVolleyCount = 5;
    public float volleyInterval = 0.25f;
    public float shotSpeed = 12f;
    public int rainCount = 6;
    public int phaseTwoRainCount = 10;
    public float rainWidth = 22f;
    public float rainHeight = 11f;
    public float rainSpeed = 9f;
    public float rainInterval = 0.12f;
    public Vector2 castOffset = new Vector2(0.55f, 0.45f);
    public Color tint = new Color(0.35f, 0.18f, 0.2f, 1f);
    public Projectile shotPrefab;
    public Hitbox slashHitbox;
    public GameObject contactDamage;
    public Transform visual;
    public LayerMask groundLayers;

    State state;
    float stateTimer;
    int facing = -1;
    int lastAttack = -1;
    bool phaseTwo;
    bool acted;
    Rigidbody2D rb;
    Health health;
    Collider2D bodyCollider;
    Animator animator;
    Transform target;
    string currentAnimation;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        bodyCollider = GetComponent<Collider2D>();
        animator = visual.GetComponentInChildren<Animator>();
        foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>(true))
            sr.color *= tint;
    }

    void OnEnable()
    {
        health.OnChanged += OnHealthChanged;
        health.OnDied += Die;
    }

    void OnDisable()
    {
        health.OnChanged -= OnHealthChanged;
        health.OnDied -= Die;
    }

    void Start()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            target = player.transform;
            SaveSystem.ApplyRun(player);
        }

        slashHitbox.gameObject.SetActive(false);
        health.invulnerable = true;
        ChangeState(State.Sleep);
    }

    void Update()
    {
        if (state != State.Dead)
            visual.localScale = new Vector3(facing, 1f, 1f);
    }

    void FixedUpdate()
    {
        if (state == State.Dead || target == null)
            return;

        stateTimer += Time.fixedDeltaTime;
        Vector2 velocity = rb.linearVelocity;
        velocity.x = 0f;

        if (state == State.Sleep)
        {
            if (Vector2.Distance(rb.position, target.position) <= wakeRange)
            {
                OnHealthChanged();
                GameEvents.OnCameraShake?.Invoke(0.35f, 0.7f);
                ChangeState(State.Roar);
            }
        }
        else if (state == State.Roar)
        {
            health.invulnerable = true;
            if (stateTimer >= roarTime)
            {
                health.invulnerable = false;
                ChangeState(State.Idle);
            }
        }
        else if (state == State.Idle)
        {
            FaceTarget();
            if (stateTimer >= (phaseTwo ? phaseTwoIdleTime : idleTime))
                ChooseAttack();
        }
        else if (state == State.Slash)
        {
            if (!acted && stateTimer >= slashWindup)
            {
                acted = true;
                StartCoroutine(SlashHit());
            }
            if (stateTimer >= slashTime)
                ChangeState(State.Idle);
        }
        else if (state == State.Dash)
        {
            if (stateTimer >= dashWindup)
            {
                velocity.x = facing * dashSpeed;
                if (WallAhead() || stateTimer >= dashWindup + dashTime)
                {
                    velocity.x = 0f;
                    ChangeState(State.Idle);
                }
            }
        }
        else if (state == State.Volley)
        {
            if (!acted)
            {
                acted = true;
                StartCoroutine(Volley());
            }
        }
        else if (state == State.Rain)
        {
            if (!acted)
            {
                acted = true;
                StartCoroutine(Rain());
            }
        }

        rb.linearVelocity = velocity;
    }

    void ChooseAttack()
    {
        if (Mathf.Abs(target.position.x - rb.position.x) <= slashRange)
        {
            ChangeState(State.Slash);
            return;
        }

        int count = phaseTwo ? 3 : 2;
        int attack = Random.Range(0, count);
        if (attack == lastAttack)
            attack = (attack + 1) % count;
        lastAttack = attack;

        if (attack == 0) ChangeState(State.Dash);
        else if (attack == 1) ChangeState(State.Volley);
        else ChangeState(State.Rain);
    }

    IEnumerator SlashHit()
    {
        slashHitbox.gameObject.SetActive(true);
        GameEvents.OnCameraShake?.Invoke(0.12f, 0.1f);
        yield return new WaitForSeconds(slashActiveTime);
        slashHitbox.gameObject.SetActive(false);
    }

    IEnumerator Volley()
    {
        int count = phaseTwo ? phaseTwoVolleyCount : volleyCount;
        for (int i = 0; i < count; i++)
        {
            FaceTarget();
            PlayAnimation("Cast", true);
            Vector2 start = rb.position + new Vector2(castOffset.x * facing, castOffset.y);
            Vector2 aim = ((Vector2)target.position + Vector2.up * 0.4f - start).normalized;
            Instantiate(shotPrefab, start, Quaternion.identity).Launch(aim * shotSpeed);
            yield return new WaitForSeconds(volleyInterval);
        }
        ChangeState(State.Idle);
    }

    IEnumerator Rain()
    {
        PlayAnimation("Cast", true);
        GameEvents.OnCameraShake?.Invoke(0.2f, 0.4f);
        int count = phaseTwo ? phaseTwoRainCount : rainCount;
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-rainWidth * 0.5f, rainWidth * 0.5f);
            if (i % 3 == 0)
                x = target.position.x;
            Instantiate(shotPrefab, new Vector2(x, rainHeight), Quaternion.identity).Launch(Vector2.down * rainSpeed);
            yield return new WaitForSeconds(rainInterval);
        }
        yield return new WaitForSeconds(0.4f);
        ChangeState(State.Idle);
    }

    void FaceTarget()
    {
        facing = target.position.x >= rb.position.x ? 1 : -1;
    }

    bool WallAhead()
    {
        Bounds bounds = bodyCollider.bounds;
        float frontX = facing > 0 ? bounds.max.x : bounds.min.x;
        return Physics2D.Raycast(new Vector2(frontX, bounds.center.y), Vector2.right * facing, 0.2f, groundLayers);
    }

    void OnHealthChanged()
    {
        GameEvents.OnBossHealthChanged?.Invoke(bossName, health.currentHealth, health.maxHealth);

        if (phaseTwo || health.IsDead() || health.currentHealth > health.maxHealth / 2)
            return;

        phaseTwo = true;
        StopAllCoroutines();
        slashHitbox.gameObject.SetActive(false);
        GameEvents.OnCameraShake?.Invoke(0.35f, 0.6f);
        ChangeState(State.Roar);
    }

    void ChangeState(State newState)
    {
        state = newState;
        stateTimer = 0f;
        acted = false;

        if (state == State.Roar) PlayAnimation("Cast");
        else if (state == State.Slash) PlayAnimation("AttackSide");
        else if (state == State.Dash) PlayAnimation("Dash");
        else if (state == State.Dead) PlayAnimation("Hurt");
        else if (state == State.Sleep || state == State.Idle) PlayAnimation("Idle");
    }

    void PlayAnimation(string animationName, bool restart = false)
    {
        if (animator == null || (!restart && animationName == currentAnimation))
            return;
        currentAnimation = animationName;
        if (restart)
            animator.Play(animationName, 0, 0f);
        else
            animator.CrossFadeInFixedTime(animationName, 0.05f);
    }

    void Die()
    {
        ChangeState(State.Dead);
        StopAllCoroutines();
        slashHitbox.gameObject.SetActive(false);
        contactDamage.SetActive(false);
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        GameEvents.OnCameraShake?.Invoke(0.5f, 1f);
        GameEvents.OnEnemyKilled?.Invoke(gameObject);
        StartCoroutine(Fade());
    }

    IEnumerator Fade()
    {
        SpriteRenderer[] renderers = visual.GetComponentsInChildren<SpriteRenderer>();
        float time = 0f;
        while (time < 2f)
        {
            time += Time.deltaTime;
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 90f * -facing, Mathf.Clamp01(time * 2f)));
            foreach (SpriteRenderer sr in renderers)
            {
                Color color = sr.color;
                color.a = 1f - Mathf.Clamp01(time - 1f);
                sr.color = color;
            }
            yield return null;
        }

        EndingSequence.trueEnding = true;
        SceneManager.LoadScene(endingScene);
    }
}
