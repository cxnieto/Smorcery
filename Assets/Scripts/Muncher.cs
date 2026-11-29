using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Muncher : MonoBehaviour
{
    enum State { Idle, Windup, Charge, Stunned, Recover, Dead }

    public float sightRange = 9f;
    public float sightHeight = 2.5f;
    public float windupTime = 0.5f;
    public float chargeSpeed = 12f;
    public float maxChargeTime = 1.6f;
    public float stunTime = 1.6f;
    public float recoverTime = 0.7f;
    public LayerMask groundLayers;
    public LayerMask playerLayers;
    public Transform visual;
    public Animator animator;
    public GameObject contactDamage;
    public GameObject gate;

    State state;
    float stateTimer;
    int facing = -1;
    Rigidbody2D rb;
    Health health;
    Collider2D bodyCollider;
    string id;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        bodyCollider = GetComponent<Collider2D>();
        id = SceneManager.GetActiveScene().name + "/" + name;
        if (SaveSystem.IsDefeated(id))
        {
            if (gate != null)
                gate.SetActive(false);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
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
        Vector2 velocity = rb.linearVelocity;
        velocity.x = 0f;

        if (state == State.Idle)
        {
            if (FacePlayer())
                ChangeState(State.Windup);
        }
        else if (state == State.Windup)
        {
            if (stateTimer >= windupTime)
                ChangeState(State.Charge);
        }
        else if (state == State.Charge)
        {
            velocity.x = facing * chargeSpeed;
            if (HitWall())
            {
                velocity.x = 0f;
                GameEvents.OnCameraShake?.Invoke(0.25f, 0.3f);
                ChangeState(State.Stunned);
            }
            else if (!FloorAhead() || stateTimer >= maxChargeTime)
            {
                velocity.x = 0f;
                ChangeState(State.Recover);
            }
        }
        else if (state == State.Stunned && stateTimer >= stunTime)
            ChangeState(State.Recover);
        else if (state == State.Recover && stateTimer >= recoverTime)
            ChangeState(State.Idle);

        rb.linearVelocity = velocity;
    }

    void ChangeState(State newState)
    {
        state = newState;
        stateTimer = 0f;
        if (state == State.Windup)
        {
            animator.CrossFadeInFixedTime("Windup", 0.05f);
            AudioManager.Play(Sfx.MuncherRoar);
        }
        else if (state == State.Charge)
        {
            animator.CrossFadeInFixedTime("Charge", 0.05f);
            AudioManager.Play(Sfx.MuncherCharge);
        }
        else if (state == State.Stunned)
        {
            animator.CrossFadeInFixedTime("Stunned", 0.05f);
            AudioManager.Play(Sfx.Slam);
        }
        else if (state != State.Dead) animator.CrossFadeInFixedTime("Idle", 0.1f);
    }

    bool FacePlayer()
    {
        Collider2D player = Physics2D.OverlapCircle(rb.position, sightRange, playerLayers);
        if (player == null)
            return false;

        Vector2 distance = (Vector2)player.transform.position - rb.position;
        if (Mathf.Abs(distance.y) > sightHeight)
            return false;

        facing = distance.x >= 0f ? 1 : -1;
        return true;
    }

    Vector2 Front()
    {
        Bounds bounds = bodyCollider.bounds;
        return new Vector2(facing > 0 ? bounds.max.x : bounds.min.x, bounds.min.y + 0.3f);
    }

    bool HitWall()
    {
        return Physics2D.Raycast(Front(), Vector2.right * facing, 0.15f, groundLayers);
    }

    bool FloorAhead()
    {
        return Physics2D.Raycast(Front() + Vector2.right * facing * 0.3f, Vector2.down, 0.7f, groundLayers);
    }

    void TakeHit(float amount, Vector2 source)
    {
        if (health.IsDead() || state == State.Charge)
            return;
        animator.Play("Hurt", 0, 0f);
    }

    void Die()
    {
        state = State.Dead;
        SaveSystem.MarkDefeated(id);
        contactDamage.SetActive(false);
        rb.simulated = false;
        if (gate != null)
            gate.SetActive(false);
        GameEvents.OnEnemyKilled?.Invoke(gameObject);
        GameEvents.OnCameraShake?.Invoke(0.3f, 0.4f);
        StartCoroutine(Collapse());
    }

    IEnumerator Collapse()
    {
        animator.Play("Stunned", 0, 0f);
        Vector3 start = visual.localScale;
        Vector3 end = new Vector3(start.x * 1.15f, 0.6f, 1f);
        float time = 0f;
        while (time < 0.55f)
        {
            time += Time.deltaTime;
            visual.localScale = Vector3.Lerp(start, end, time / 0.55f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
