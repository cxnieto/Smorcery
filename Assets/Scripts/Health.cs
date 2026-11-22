using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHealth = 5;
    public float invulnerableTime = 1f;
    public int currentHealth;
    public bool invulnerable;

    public Action<int, Vector2> OnDamaged;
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
        return currentHealth <= 0;
    }

    public bool IsBlinking()
    {
        return invulnerableTimer > 0f;
    }

    public bool TakeDamage(int amount, Vector2 source)
    {
        if (IsDead() || invulnerable || invulnerableTimer > 0f)
            return false;

        currentHealth -= amount;
        if (currentHealth < 0)
            currentHealth = 0;
        invulnerableTimer = invulnerableTime;

        OnDamaged?.Invoke(amount, source);
        OnChanged?.Invoke();
        if (IsDead())
            OnDied?.Invoke();
        return true;
    }

    public void LoseHealth(int amount)
    {
        if (IsDead())
            return;

        currentHealth -= amount;
        if (currentHealth < 1)
            currentHealth = 1;
        OnChanged?.Invoke();
    }

    public void Kill()
    {
        if (IsDead())
            return;

        currentHealth = 0;
        OnChanged?.Invoke();
        OnDied?.Invoke();
    }

    public void SetHealth(int value)
    {
        if (IsDead())
            return;

        currentHealth = Mathf.Clamp(value, 1, maxHealth);
        OnChanged?.Invoke();
    }

    public void Heal()
    {
        currentHealth = maxHealth;
        OnChanged?.Invoke();
    }
}
