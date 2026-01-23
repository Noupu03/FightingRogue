using UnityEngine;
using System.Collections;

public class TimeManager : MonoBehaviour 
{
    public void StartHitStop(int Damage, float timeScaleValue)
    {
        StartCoroutine(HitStop(Damage, timeScaleValue));
    }

    IEnumerator HitStop(int Damage, float timeScaleValue)
    {
        float hitStopTime = Damage / 300;
        hitStopTime = Mathf.Max(hitStopTime, 0.1f); // 최소 데미지 1 보장
        Time.timeScale = timeScaleValue;
        yield return new WaitForSecondsRealtime(hitStopTime);
        Time.timeScale = 1.0f;
    }
}
