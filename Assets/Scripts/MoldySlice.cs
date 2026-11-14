using System.Collections;
using UnityEngine;

public class MoldySlice : MonoBehaviour
{
    enum State { Idle, Spit, Hurt, Dead }

    public float sightRange = 9f;
    public float spitCooldown = 2f;
    public float spitDelay = 0.4f;
    public float spitTime = 0.8f;
    public float sporeFlightTime = 0.9f;
    public float hurtTime = 0.25f;
    public Vector2 mouthOffset = new Vector2(0f, 0.45f);
    public Spore sporePrefab;
    public LayerMask playerLayers;
    public Transform visual;
    public Animator animator;
    public GameObject contactDamage;

    State state;
    float stateTimer;
    float cooldownTimer;
    int facing = -1;
    bool spat;
    Health health;
    Transform target;

    void Awake()
    {
        health = GetComponent<Health>();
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
        ChangeState(State.Idle);
        cooldownTimer = spitCooldown * 0.5f;
    }

    void Update()
    {
        if (state == State.Dead)
            return;

        stateTimer += Time.deltaTime;
        cooldownTimer -= Time.deltaTime;
        visual.localScale = new Vector3(facing, 1f, 1f);

        if (state == State.Idle)
        {
            if (cooldownTimer <= 0f && FindPlayer())
                ChangeState(State.Spit);
        }
        else if (state == State.Spit)
        {
            if (!spat && stateTimer >= spitDelay)
            {
                spat = true;
                Shoot();
            }
            if (stateTimer >= spitTime)
            {
                cooldownTimer = spitCooldown;
                ChangeState(State.Idle);
            }
        }
        else if (state == State.Hurt)
        {
            if (stateTimer >= hurtTime)
                ChangeState(State.Idle);
        }
    }

    bool FindPlayer()
    {
        Collider2D player = Physics2D.OverlapCircle(transform.position, sightRange, playerLayers);
        if (player == null)
            return false;

        target = player.transform;
        facing = target.position.x >= transform.position.x ? 1 : -1;
        return true;
    }

    void Shoot()
    {
        if (target == null)
            return;

        Vector2 start = (Vector2)transform.position + new Vector2(mouthOffset.x * facing, mouthOffset.y);
        Vector2 end = (Vector2)target.position + new Vector2(0f, 0.4f);
        Vector2 gravity = Physics2D.gravity * sporePrefab.GetComponent<Rigidbody2D>().gravityScale;
        float time = sporeFlightTime;
        Vector2 velocity = (end - start - 0.5f * gravity * time * time) / time;

        Spore spore = Instantiate(sporePrefab, start, Quaternion.identity);
        spore.Launch(velocity);
    }

    void ChangeState(State newState)
    {
        state = newState;
        stateTimer = 0f;
        spat = false;
        if (animator == null)
            return;

        if (state == State.Spit) animator.CrossFadeInFixedTime("Spit", 0.05f);
        else if (state == State.Hurt) animator.CrossFadeInFixedTime("Hurt", 0.05f);
        else animator.CrossFadeInFixedTime("Idle", 0.05f);
    }

    void TakeHit(int amount, Vector2 source)
    {
        if (health.IsDead())
            return;
        ChangeState(State.Hurt);
    }

    void Die()
    {
        ChangeState(State.Dead);
        contactDamage.SetActive(false);
        GetComponent<Rigidbody2D>().simulated = false;
        GameEvents.OnEnemyKilled?.Invoke(gameObject);
        StartCoroutine(Squish());
    }

    IEnumerator Squish()
    {
        Vector3 start = visual.localScale;
        Vector3 end = new Vector3(start.x * 1.3f, 0.1f, 1f);
        float time = 0f;
        while (time < 0.25f)
        {
            time += Time.deltaTime;
            visual.localScale = Vector3.Lerp(start, end, time / 0.25f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
