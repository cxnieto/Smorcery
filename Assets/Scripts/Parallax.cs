using UnityEngine;

[DefaultExecutionOrder(100)]
public class Parallax : MonoBehaviour
{
    public Vector2 factor = new Vector2(0.6f, 0.3f);

    Transform cam;
    Vector3 anchor;

    void Start()
    {
        cam = Camera.main.transform;
        anchor = transform.position;
    }

    void LateUpdate()
    {
        Vector3 offset = cam.position - anchor;
        transform.position = anchor + new Vector3(offset.x * factor.x, offset.y * factor.y, 0f);
    }
}
