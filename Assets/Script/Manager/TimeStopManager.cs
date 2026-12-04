using UnityEngine;

// 타격 순간의 시간 정지(히트스톱). 겹치면 가장 늦게 끝나는 시점까지, 가장 느린 속도로 유지한다.
public class TimeStopManager : MonoBehaviour
{
    private const float MinSeconds = 0.2f;
    private const float DamagePerSecond = 300f;

    public static TimeStopManager Current { get; private set; }

    private bool stopping;
    private float resumeAt;

    private void Awake()
    {
        Current = this;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public void StartHitStop(int damage, float timeScale = 0f)
    {
        float until = Time.unscaledTime + Mathf.Max(damage / DamagePerSecond, MinSeconds);

        resumeAt = stopping ? Mathf.Max(resumeAt, until) : until;
        Time.timeScale = stopping ? Mathf.Min(Time.timeScale, timeScale) : timeScale;
        stopping = true;
    }

    public void Cancel()
    {
        stopping = false;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        // 일시정지 중이라면 MatchMenu 가 같은 프레임 끝에 다시 멈춘다.
        if (stopping && Time.unscaledTime >= resumeAt) Cancel();
    }
}
