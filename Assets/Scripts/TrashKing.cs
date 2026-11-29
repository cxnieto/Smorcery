using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TrashKing : MonoBehaviour
{
    enum State { Sleep, Roar, Idle, Leap, Slam, Toss, Charge, Dead }

    public string bossName = "Rey Basura";
    public string endingScene = "Ending";
    public GameObject gate;
    public float endingDelay = 1.5f;
    public float wakeRange = 9f;
    public float roarTime = 1.2f;
    public float idleTime = 1.2f;
    public float phaseTwoIdleTime = 0.6f;
    public float leapSpeed = 13f;
    public float maxLeapDistance = 10f;
    public float slamTime = 0.6f;
    public float slamActiveTime = 0.15f;
    public float tossDelay = 0.45f;
    public float tossTime = 1f;
    public int tossCount = 3;
    public int phaseTwoTossCount = 5;
    public float tossSpread = 3f;
    public float tossFlightTime = 1f;
    public float chargeWindup = 0.7f;
    public float chargeSpeed = 15f;
    public float chargeMaxTime = 2f;
    public Vector2 mouthOffset = new Vector2(0.8f, 1.8f);
    public Projectile trashPrefab;
    public Hitbox slamHitbox;
    public GameObject contactDamage;
    public Transform visual;
    public Animator animator;
    public SpriteRenderer bagRenderer;
    public Sprite tornBag;
    public GameObject core;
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
    Transform target;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        bodyCollider = GetComponent<Collider2D>();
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
            target = player.transform;

        slamHitbox.gameObject.SetActive(false);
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

        if (state == State.Sleep)
        {
            velocity.x = 0f;
            if (Vector2.Distance(rb.position, target.position) <= wakeRange)
            {
                gate.SetActive(true);
                AudioManager.Play(Sfx.BossWake);
                AudioManager.SetMusic(Music.Boss);
                OnHealthChanged();
                GameEvents.OnCameraShake?.Invoke(0.3f, 0.6f);
                ChangeState(State.Roar);
            }
        }
        else if (state == State.Roar)
        {
            velocity.x = 0f;
            health.invulnerable = true;
            if (stateTimer >= roarTime)
            {
                health.invulnerable = false;
                ChangeState(State.Idle);
            }
        }
        else if (state == State.Idle)
        {
            velocity.x = 0f;
            FaceTarget();
            if (stateTimer >= (phaseTwo ? phaseTwoIdleTime : idleTime))
                velocity = ChooseAttack(velocity);
        }
        else if (state == State.Leap)
        {
            if (IsGrounded() && stateTimer > 0.2f)
            {
                velocity.x = 0f;
                ChangeState(State.Slam);
                StartCoroutine(SlamHit());
            }
        }
        else if (state == State.Slam)
        {
            velocity.x = 0f;
            if (stateTimer >= slamTime)
                ChangeState(State.Idle);
        }
        else if (state == State.Toss)
        {
            velocity.x = 0f;
            if (!acted && stateTimer >= tossDelay)
            {
                acted = true;
                Toss();
            }
            if (stateTimer >= tossTime)
                ChangeState(State.Idle);
        }
        else if (state == State.Charge)
        {
            if (stateTimer < chargeWindup)
                velocity.x = 0f;
            else
            {
                if (!acted)
                {
                    acted = true;
                    PlayAnimation("Charge");
                }
                velocity.x = facing * chargeSpeed;
                if (WallAhead() || stateTimer >= chargeWindup + chargeMaxTime)
                {
                    velocity.x = 0f;
                    GameEvents.OnCameraShake?.Invoke(0.3f, 0.3f);
                    ChangeState(State.Idle);
                }
            }
        }

        rb.linearVelocity = velocity;
    }

    Vector2 ChooseAttack(Vector2 velocity)
    {
        int count = phaseTwo ? 3 : 2;
        int attack = Random.Range(0, count);
        if (attack == lastAttack)
            attack = (attack + 1) % count;
        lastAttack = attack;

        if (attack == 1)
        {
            ChangeState(State.Toss);
            return velocity;
        }
        if (attack == 2)
        {
            ChangeState(State.Charge);
            return velocity;
        }

        float gravity = -Physics2D.gravity.y * rb.gravityScale;
        float flightTime = 2f * leapSpeed / gravity;
        float distance = Mathf.Clamp(target.position.x - rb.position.x, -maxLeapDistance, maxLeapDistance);
        ChangeState(State.Leap);
        return new Vector2(distance / flightTime, leapSpeed);
    }

    IEnumerator SlamHit()
    {
        slamHitbox.gameObject.SetActive(true);
        GameEvents.OnCameraShake?.Invoke(0.35f, 0.25f);
        yield return new WaitForSeconds(slamActiveTime);
        slamHitbox.gameObject.SetActive(false);
    }

    void Toss()
    {
        int count = phaseTwo ? phaseTwoTossCount : tossCount;
        Vector2 start = rb.position + new Vector2(mouthOffset.x * facing, mouthOffset.y);
        Vector2 gravity = Physics2D.gravity * trashPrefab.GetComponent<Rigidbody2D>().gravityScale;
        float time = tossFlightTime;

        for (int i = 0; i < count; i++)
        {
            float offset = count == 1 ? 0f : Mathf.Lerp(-tossSpread, tossSpread, (float)i / (count - 1));
            Vector2 end = new Vector2(target.position.x + offset, target.position.y + 0.4f);
            Vector2 velocity = (end - start - 0.5f * gravity * time * time) / time;
            Projectile trash = Instantiate(trashPrefab, start, Quaternion.identity);
            trash.Launch(velocity);
        }
    }

    void FaceTarget()
    {
        facing = target.position.x >= rb.position.x ? 1 : -1;
    }

    bool IsGrounded()
    {
        return Physics2D.OverlapBox(rb.position, new Vector2(bodyCollider.bounds.size.x * 0.8f, 0.1f), 0f, groundLayers);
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
        slamHitbox.gameObject.SetActive(false);
        bagRenderer.sprite = tornBag;
        core.SetActive(true);
        GameEvents.OnCameraShake?.Invoke(0.3f, 0.5f);
        ChangeState(State.Roar);
    }

    void ChangeState(State newState)
    {
        state = newState;
        stateTimer = 0f;
        acted = false;

        if (state == State.Roar) PlayAnimation("Roar");
        else if (state == State.Leap) PlayAnimation("Leap");
        else if (state == State.Slam) PlayAnimation("Slam");
        else if (state == State.Toss) PlayAnimation("Toss");
        else if (state == State.Charge) PlayAnimation("Windup");
        else if (state == State.Dead) PlayAnimation("Dead");
        else PlayAnimation("Idle");
    }

    void PlayAnimation(string animationName)
    {
        if (animator != null)
            animator.CrossFadeInFixedTime(animationName, 0.05f);
    }

    void Die()
    {
        ChangeState(State.Dead);
        StopAllCoroutines();
        slamHitbox.gameObject.SetActive(false);
        contactDamage.SetActive(false);
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        GameEvents.OnCameraShake?.Invoke(0.5f, 0.8f);
        GameEvents.OnEnemyKilled?.Invoke(gameObject);
        StartCoroutine(Collapse());
    }

    IEnumerator Collapse()
    {
        Vector3 start = visual.localScale;
        Vector3 end = new Vector3(start.x * 1.3f, 0.05f, 1f);
        float time = 0f;
        while (time < 1f)
        {
            time += Time.deltaTime;
            visual.localScale = Vector3.Lerp(start, end, time);
            yield return null;
        }
        yield return new WaitForSeconds(endingDelay);
        SaveSystem.SaveRun(target.GetComponent<PlayerController>());
        SceneManager.LoadScene(endingScene);
    }
}
