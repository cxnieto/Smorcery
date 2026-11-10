using System.Collections;
using UnityEngine;

public class GummyBear : MonoBehaviour
{
    enum State { Patrol, Alert, Leap, Recover, Hurt, Dead }

    public float patrolSpeed = 1.5f;
    public float sightRange = 5f;
    public float sightHeight = 1.5f;
    public float alertTime = 0.5f;
    public Vector2 leapVelocity = new Vector2(5f, 7f);
    public float recoverTime = 0.6f;
    public Vector2 knockback = new Vector2(4f, 3f);
    public float hurtTime = 0.25f;
    public LayerMask groundLayers;
    public LayerMask playerLayers;
    public Transform visual;
    public Animator animator;
    public GameObject contactDamage;

    State state;
    float stateTimer;
    int facing = 1;
    Rigidbody2D rb;
    Health health;
    Collider2D bodyCollider;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        bodyCollider = GetComponent<Collider2D>();
    }

    void OnEnable()
    {
        health.OnDamaged += TakeHit;
        health.OnDied += Die;
    }

    void OnDisable()
    {
        health.OnDamaged -= TakeHit;
        health.OnDied -= Die;
    }

    void Start()
    {
        ChangeState(State.Patrol);
    }

    void Update()
    {
        if (state != State.Dead)
            visual.localScale = new Vector3(facing, 1f, 1f);
    }

    void FixedUpdate()
    {
        if (state == State.Dead)
            return;

        stateTimer += Time.fixedDeltaTime;
        bool grounded = Physics2D.OverlapBox(rb.position, new Vector2(0.4f, 0.1f), 0f, groundLayers);
        Vector2 velocity = rb.linearVelocity;

        if (state == State.Patrol)
        {
            if (grounded && ShouldTurn())
                facing = -facing;
            velocity.x = facing * patrolSpeed;

            if (grounded && CanSeePlayer())
            {
                velocity.x = 0f;
                ChangeState(State.Alert);
            }
        }
        else if (state == State.Alert)
        {
            velocity.x = 0f;
            if (stateTimer >= alertTime)
            {
                velocity = new Vector2(facing * leapVelocity.x, leapVelocity.y);
                ChangeState(State.Leap);
            }
        }
        else if (state == State.Leap)
        {
            if (grounded && stateTimer > 0.1f)
            {
                velocity.x = 0f;
                ChangeState(State.Recover);
            }
        }
        else if (state == State.Recover)
        {
            velocity.x = 0f;
            if (stateTimer >= recoverTime)
                ChangeState(State.Patrol);
        }
        else if (state == State.Hurt)
        {
            if (grounded && stateTimer >= hurtTime)
                ChangeState(State.Patrol);
        }

        rb.linearVelocity = velocity;
    }

    void ChangeState(State newState)
    {
        state = newState;
        stateTimer = 0f;
        if (animator == null)
            return;

        if (state == State.Patrol) animator.CrossFadeInFixedTime("Walk", 0.05f);
        else if (state == State.Alert) animator.CrossFadeInFixedTime("Alert", 0.05f);
        else if (state == State.Leap) animator.CrossFadeInFixedTime("Leap", 0.05f);
        else if (state == State.Hurt) animator.CrossFadeInFixedTime("Hurt", 0.05f);
        else animator.CrossFadeInFixedTime("Idle", 0.05f);
    }

    bool ShouldTurn()
    {
        Bounds bounds = bodyCollider.bounds;
        float frontX = facing > 0 ? bounds.max.x : bounds.min.x;
        Vector2 front = new Vector2(frontX, bounds.min.y + 0.1f);

        bool wall = Physics2D.Raycast(front, Vector2.right * facing, 0.1f, groundLayers);
        bool floor = Physics2D.Raycast(front + Vector2.right * facing * 0.15f, Vector2.down, 0.4f, groundLayers);
        return wall || !floor;
    }

    bool CanSeePlayer()
    {
        Collider2D player = Physics2D.OverlapCircle(rb.position, sightRange, playerLayers);
        if (player == null)
            return false;

        Vector2 distance = (Vector2)player.transform.position - rb.position;
        if (Mathf.Abs(distance.y) > sightHeight)
            return false;
        if (Mathf.Sign(distance.x) != facing && Mathf.Abs(distance.x) > 1.5f)
            return false;

        facing = distance.x >= 0f ? 1 : -1;
        return true;
    }

    void TakeHit(int amount, Vector2 source)
    {
        if (health.IsDead())
            return;
        float direction = transform.position.x > source.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(direction * knockback.x, knockback.y);
        ChangeState(State.Hurt);
    }

    void Die()
    {
        ChangeState(State.Dead);
        contactDamage.SetActive(false);
        rb.simulated = false;
        GameEvents.OnEnemyKilled?.Invoke(gameObject);
        StartCoroutine(Squish());
    }

    IEnumerator Squish()
    {
        Vector3 start = visual.localScale;
        Vector3 end = new Vector3(start.x * 1.4f, 0.1f, 1f);
        float time = 0f;
        while (time < 0.2f)
        {
            time += Time.deltaTime;
            visual.localScale = Vector3.Lerp(start, end, time / 0.2f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
