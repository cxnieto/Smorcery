using System;
using UnityEngine;

public static class GameEvents
{
    public static Action<int, int> OnPlayerHealthChanged;
    public static Action OnPlayerDied;
    public static Action<GameObject> OnEnemyKilled;
    public static Action<float, float> OnCameraShake;
    public static Action<float, float> OnHeatChanged;
    public static Action<int, int> OnBurnChanged;
    public static Action OnGameSaved;
}
