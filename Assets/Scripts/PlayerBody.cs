using UnityEngine;

public class PlayerBody : MonoBehaviour
{
    public GrahamHalf halfPrefab;
    public string[] legNames = { "leg_back", "leg_front" };
    public Vector2 dropOffset = new Vector2(0f, 0.2f);
    public float legHeight = 0.29f;

    [HideInInspector] public bool IsWhole = true;

    Health health;
    PlayerMagic magic;
    CapsuleCollider2D capsule;
    Vector2 fullSize;
    Vector2 fullOffset;
    GameObject[] legs;
    Transform rig;
    GrahamHalf droppedHalf;
    float storedHealth;

    void Awake()
    {
        health = GetComponent<Health>();
        magic = GetComponent<PlayerMagic>();
        rig = GetComponentInChildren<Animator>().transform;
        capsule = GetComponent<CapsuleCollider2D>();
        fullSize = capsule.size;
        fullOffset = capsule.offset;

        legs = new GameObject[legNames.Length];
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
            for (int i = 0; i < legNames.Length; i++)
                if (child.name == legNames[i])
                    legs[i] = child.gameObject;
    }

    public void Split()
    {
        if (!IsWhole || health.IsDead())
            return;

        float kept = Mathf.Ceil(health.currentHealth * 0.5f);
        storedHealth = health.currentHealth - kept;
        health.SetHealth(kept);

        IsWhole = false;
        SetLegs(false);
        if (magic != null)
            magic.StopCharging();

        droppedHalf = Instantiate(halfPrefab, transform.position + (Vector3)dropOffset, Quaternion.identity);
        droppedHalf.owner = this;
        GameEvents.OnCameraShake?.Invoke(0.15f, 0.15f);
    }

    public void Rejoin()
    {
        if (IsWhole)
            return;

        IsWhole = true;
        SetLegs(true);
        health.SetHealth(health.currentHealth + storedHealth);
        storedHealth = 0f;

        if (droppedHalf != null)
            Destroy(droppedHalf.gameObject);
        GameEvents.OnHint?.Invoke("");
    }

    void SetLegs(bool visible)
    {
        foreach (GameObject leg in legs)
            if (leg != null)
                leg.SetActive(visible);
        float cut = visible ? 0f : legHeight;
        rig.localPosition = new Vector3(0f, -cut, 0f);
        capsule.size = new Vector2(fullSize.x, fullSize.y - cut);
        capsule.offset = new Vector2(fullOffset.x, fullOffset.y - cut * 0.5f);
    }
}
