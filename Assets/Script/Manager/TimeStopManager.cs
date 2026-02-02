using UnityEngine;
using System.Collections;
public class TimeStopManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void StartHitStop(int Damage, float timeScaleValue = 0)
    {
        StartCoroutine(HitStop(Damage, timeScaleValue));
    }

    IEnumerator HitStop(int Damage, float timeScaleValue)
    {
        float hitStopTime = Damage / 300f;
        hitStopTime = Mathf.Max(hitStopTime, 0.25f); // 최소 데미지 1 보장
        Time.timeScale = timeScaleValue;
        yield return new WaitForSecondsRealtime(hitStopTime);
        Time.timeScale = 1.0f;
    }
}
