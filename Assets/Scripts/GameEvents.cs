using System;
using UnityEngine;

public static class GameEvents
{
    public static Action<float, float> OnPlayerHealthChanged;
    public static Action OnPlayerDied;
    public static Action<GameObject> OnEnemyKilled;
    public static Action<GameObject> OnEnemySpawned;
    public static Action<string, float, float> OnBossHealthChanged;
    public static Action<string> OnHint;
    public static Action<float, float> OnCameraShake;
    public static Action<float, float> OnChargeChanged;
    public static Action OnGameSaved;
    public static Action<float> OnPlayerDealtDamage;
    public static Action<float, float> OnUltChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        OnPlayerHealthChanged = null;
        OnPlayerDied = null;
        OnEnemyKilled = null;
        OnEnemySpawned = null;
        OnBossHealthChanged = null;
        OnHint = null;
        OnCameraShake = null;
        OnChargeChanged = null;
        OnGameSaved = null;
        OnPlayerDealtDamage = null;
        OnUltChanged = null;
        Application.targetFrameRate = 120;
    }
}
