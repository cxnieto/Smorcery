using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 5f;
    public float invulnerableTime = 1f;
    public float currentHealth;
    public bool invulnerable;

    public Action<float, Vector2> OnDamaged;
    public Action OnChanged;
    public Action OnDied;

    float invulnerableTimer;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Update()
    {
        if (invulnerableTimer > 0f)
            invulnerableTimer -= Time.deltaTime;
    }

    public bool IsDead()
    {
        return currentHealth <= 0f;
    }

    public bool IsBlinking()
    {
        return invulnerableTimer > 0f;
    }

    public bool TakeDamage(float amount, Vector2 source)
    {
        if (IsDead() || invulnerable || invulnerableTimer > 0f)
            return false;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        invulnerableTimer = invulnerableTime;

        OnDamaged?.Invoke(amount, source);
        OnChanged?.Invoke();
        if (IsDead())
            OnDied?.Invoke();
        return true;
    }

    public void Kill()
    {
        if (IsDead())
            return;

        currentHealth = 0f;
        OnChanged?.Invoke();
        OnDied?.Invoke();
    }

    public void SetHealth(float value)
    {
        if (IsDead())
            return;

        currentHealth = Mathf.Clamp(value, 1f, maxHealth);
        OnChanged?.Invoke();
    }

    public void Heal()
    {
        currentHealth = maxHealth;
        OnChanged?.Invoke();
    }
}
