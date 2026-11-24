using UnityEngine;

public class CookieBlast : MonoBehaviour
{
    public float speed = 11f;
    public float spinSpeed = 540f;
    public float lifeTime = 2f;
    public Transform visual;

    Rigidbody2D rb;
    int direction;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        GetComponent<Hitbox>().OnHit += target => GameEvents.OnCameraShake?.Invoke(0.3f, 0.15f);
    }

    public void Launch(int launchDirection)
    {
        direction = launchDirection;
        rb.linearVelocity = new Vector2(direction * speed, 0f);
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        visual.Rotate(0f, 0f, -direction * spinSpeed * Time.deltaTime);
    }
}
