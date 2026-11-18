using System;
using UnityEngine;

public static class GameEvents
{
    public static Action<int, int> OnPlayerHealthChanged;
    public static Action OnPlayerDied;
    public static Action<GameObject> OnEnemyKilled;
    public static Action<GameObject> OnEnemySpawned;
    public static Action<LevelExit> OnPortalUsed;
    public static Action<string, int, int> OnBossHealthChanged;
    public static Action<string> OnHint;
    public static Action<float, float> OnCameraShake;
    public static Action<float, float> OnHeatChanged;
    public static Action<int, int> OnBurnChanged;
    public static Action OnGameSaved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        OnPlayerHealthChanged = null;
        OnPlayerDied = null;
        OnEnemyKilled = null;
        OnEnemySpawned = null;
        OnPortalUsed = null;
        OnBossHealthChanged = null;
        OnHint = null;
        OnCameraShake = null;
        OnHeatChanged = null;
        OnBurnChanged = null;
        OnGameSaved = null;
        Application.targetFrameRate = 120;
    }
}
