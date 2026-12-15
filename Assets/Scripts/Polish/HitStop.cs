using System.Collections;
using UnityEngine;

public class HitStop : MonoBehaviour
{
    private float seconds = 0.05f;
    private bool stopping;

    public void Init(float duration) => seconds = duration;

    private void OnEnable() => GameEvents.OnPlayerDealtDamage += OnHit;
    private void OnDisable() => GameEvents.OnPlayerDealtDamage -= OnHit;

    private void OnHit(float damage)
    {
        if (stopping || seconds <= 0f || !Mathf.Approximately(Time.timeScale, 1f)) return;
        StartCoroutine(Freeze());
    }

    private IEnumerator Freeze()
    {
        stopping = true;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        if (Mathf.Approximately(Time.timeScale, 0.05f)) Time.timeScale = 1f;
        stopping = false;
    }
}
