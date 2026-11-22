using UnityEngine;

public class FireShot : MonoBehaviour
{
    public float lifeTime = 3f;
    public LayerMask groundLayers;

    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        GetComponent<Hitbox>().OnHit += target => Destroy(gameObject);
        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
    }

    void FixedUpdate()
    {
        if (Physics2D.OverlapCircle(rb.position, 0.1f, groundLayers))
            Destroy(gameObject);
    }
}
