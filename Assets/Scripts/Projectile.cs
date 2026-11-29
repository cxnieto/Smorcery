using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 14f;
    public float lifeTime = 3f;
    public int maxHits = 1;
    public float spinSpeed;
    public Transform visual;
    public bool faceVelocity;
    public bool groundOnlyFalling;
    public bool playerShot;
    public float hitShake;
    public LayerMask groundLayers;

    Rigidbody2D rb;
    Hitbox hitbox;
    int hits;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Hitbox>();
        hitbox.OnHit += OnHit;
        if (visual == null)
            visual = transform;
        Destroy(gameObject, lifeTime);
    }

    public void Launch(int direction)
    {
        transform.localScale = new Vector3(direction, 1f, 1f);
        Launch(new Vector2(direction * speed, 0f));
    }

    public void Launch(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
        if (faceVelocity)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
    }

    void Update()
    {
        visual.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        if (groundOnlyFalling && rb.linearVelocity.y >= 0f)
            return;
        if (Physics2D.OverlapCircle(rb.position, 0.1f, groundLayers))
            Destroy(gameObject);
    }

    void OnHit(Health target)
    {
        hits++;
        if (playerShot)
            GameEvents.OnPlayerDealtDamage?.Invoke(hitbox.damage);
        if (hitShake > 0f)
            GameEvents.OnCameraShake?.Invoke(hitShake, 0.1f);
        if (maxHits > 0 && hits >= maxHits)
            Destroy(gameObject);
    }
}
