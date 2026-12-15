using UnityEngine;

public class PlayerFx : MonoBehaviour
{
    [SerializeField] private float runPuffInterval = 0.2f;
    [SerializeField] private float landSpeed = 7f;

    private PlayerController player;
    private Rigidbody2D body;
    private Collider2D hitbox;
    private ParticleSystem dust;
    private bool wasGrounded = true;
    private bool wasDashing;
    private float lastVerticalSpeed;
    private float runTimer;

    private void Start()
    {
        player = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        SmorceryKit kit = SmorceryKit.Load();
        Color color = kit != null ? kit.dustColor : new Color(0.85f, 0.75f, 0.6f, 0.8f);
        dust = Puffs.Make("Dust", null, transform.position, color, color * 0.85f, 0.9f, 0.6f, 1.6f, false, 0f, 20);
    }

    private void Update()
    {
        if (player == null || body == null) return;

        bool grounded = player.isGrounded;
        Vector2 velocity = body.linearVelocity;

        if (grounded && !wasGrounded && lastVerticalSpeed < -landSpeed) Emit(14, 1.4f);
        if (!grounded && wasGrounded && velocity.y > 4f) Emit(7, 0.8f);
        if (player.isDashing && !wasDashing) Emit(12, 2f);

        if (grounded && Mathf.Abs(velocity.x) > 3f && !player.isDashing)
        {
            runTimer -= Time.deltaTime;
            if (runTimer <= 0f)
            {
                runTimer = runPuffInterval;
                Emit(3, 0.6f);
            }
        }

        wasGrounded = grounded;
        wasDashing = player.isDashing;
        lastVerticalSpeed = velocity.y;
    }

    private void Emit(int count, float speedScale)
    {
        Vector3 feet = transform.position;
        if (hitbox != null) feet.y = hitbox.bounds.min.y + 0.1f;
        dust.transform.position = feet;
        var parameters = new ParticleSystem.EmitParams { applyShapeToPosition = true };
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = new Vector2(Random.Range(-1f, 1f), Random.Range(0.1f, 0.6f)).normalized;
            parameters.velocity = direction * Random.Range(0.6f, 1.6f) * speedScale;
            dust.Emit(parameters, 1);
        }
    }
}
