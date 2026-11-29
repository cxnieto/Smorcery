using System;
using System.Collections.Generic;
using UnityEngine;

public class Hitbox : MonoBehaviour
{
    public float damage = 1f;
    public bool oncePerActivation = true;
    public bool killInstantly;
    public Action<Health> OnHit;

    List<Health> alreadyHit = new List<Health>();
    Health owner;

    void Awake()
    {
        owner = GetComponentInParent<Health>();
    }

    void OnEnable()
    {
        alreadyHit.Clear();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryHit(other);
    }

    void TryHit(Collider2D other)
    {
        Health target = other.GetComponentInParent<Health>();
        if (target == null || target == owner || target.IsDead())
            return;
        if (oncePerActivation && alreadyHit.Contains(target))
            return;

        if (killInstantly)
        {
            target.Kill();
            return;
        }

        if (target.TakeDamage(damage, transform.position))
        {
            alreadyHit.Add(target);
            OnHit?.Invoke(target);
        }
    }
}
