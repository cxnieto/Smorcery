using System;
using UnityEngine;

public static class GameEvents
{
    public static Action<int, int> OnPlayerHealthChanged;
    public static Action OnPlayerDied;
    public static Action<GameObject> OnEnemyKilled;
    public static Action<GameObject> OnEnemySpawned;
    public static Action<string, int, int> OnBossHealthChanged;
    public static Action<string> OnHint;
    public static Action<float, float> OnCameraShake;
    public static Action<float, float> OnHeatChanged;
    public static Action<int, int> OnBurnChanged;
    public static Action OnGameSaved;
    public static Action<int> OnPlayerDealtDamage;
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
        OnHeatChanged = null;
        OnBurnChanged = null;
        OnGameSaved = null;
        OnPlayerDealtDamage = null;
        OnUltChanged = null;
        Application.targetFrameRate = 120;
    }
}
