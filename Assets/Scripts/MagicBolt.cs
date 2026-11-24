using UnityEngine;

public class MagicBolt : MonoBehaviour
{
    public float speed = 14f;
    public float lifeTime = 1.2f;
    public int maxHits = 2;
    public LayerMask groundLayers;

    Rigidbody2D rb;
    Hitbox hitbox;
    int hits;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Hitbox>();
        hitbox.OnHit += OnHit;
    }

    public void Launch(int direction, int damage, float size)
    {
        hitbox.damage = damage;
        transform.localScale = new Vector3(direction * size, size, 1f);
        rb.linearVelocity = new Vector2(direction * speed, 0f);
        Destroy(gameObject, lifeTime);
    }

    void FixedUpdate()
    {
        if (Physics2D.OverlapCircle(rb.position, 0.08f, groundLayers))
            Destroy(gameObject);
    }

    void OnHit(Health target)
    {
        hits++;
        GameEvents.OnPlayerDealtDamage?.Invoke(hitbox.damage);
        GameEvents.OnCameraShake?.Invoke(0.12f, 0.08f);
        if (hits >= maxHits)
            Destroy(gameObject);
    }
}
