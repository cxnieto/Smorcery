using UnityEngine;

public class Spore : MonoBehaviour
{
    public float lifeTime = 3f;
    public float spinSpeed = 360f;
    public LayerMask groundLayers;

    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        GetComponent<Hitbox>().OnHit += OnHit;
        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
    }

    void FixedUpdate()
    {
        transform.Rotate(0f, 0f, -spinSpeed * Time.fixedDeltaTime);
        if (rb.linearVelocity.y < 0f && Physics2D.OverlapCircle(rb.position, 0.08f, groundLayers))
            Destroy(gameObject);
    }

    void OnHit(Health target)
    {
        Destroy(gameObject);
    }
}
