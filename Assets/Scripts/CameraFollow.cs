using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 1.5f);
    public float smoothTime = 0.15f;
    public float snapDistance = 8f;

    Vector3 followPosition;
    Vector3 velocity;
    float shakeStrength;
    float shakeTimer;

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
        followPosition = transform.position;
        if (target != null)
            followPosition = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
    }

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 goal = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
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
