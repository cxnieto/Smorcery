using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 1.5f);
    public float smoothTime = 0.15f;
    public float snapDistance = 8f;
    public float lookAhead = 1.6f;
    public float lookAheadSpeed = 3f;

    Vector3 followPosition;
    Vector3 velocity;
    float shakeStrength;
    float shakeTimer;
    float look;
    PlayerController player;

    void OnEnable()
    {
        GameEvents.OnCameraShake += Shake;
    }

    void OnDisable()
    {
        GameEvents.OnCameraShake -= Shake;
    }

    void Start()
    {
        if (target != null)
            player = target.GetComponent<PlayerController>();
        followPosition = transform.position;
        if (target != null)
            followPosition = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
    }

    void LateUpdate()
    {
        if (target != null)
        {
            if (player != null)
                look = Mathf.MoveTowards(look, player.facing * lookAhead, lookAheadSpeed * Time.deltaTime);
            Vector3 goal = new Vector3(target.position.x + offset.x + look, target.position.y + offset.y, transform.position.z);
            if (Vector3.Distance(followPosition, goal) > snapDistance)
            {
                followPosition = goal;
                velocity = Vector3.zero;
            }
            else
                followPosition = Vector3.SmoothDamp(followPosition, goal, ref velocity, smoothTime);
        }

        Vector3 shake = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            shake = Random.insideUnitCircle * shakeStrength;
        }
        transform.position = followPosition + shake;
    }

    void Shake(float strength, float duration)
    {
        shakeStrength = strength;
        shakeTimer = duration;
    }
}
