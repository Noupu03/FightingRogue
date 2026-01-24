using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Time.timeScale이 0(또는 임계값 이하)인 동안 HitStop 스냅샷으로 전환,
/// 정상 시간으로 복귀하면 Normal 스냅샷으로 복귀.
/// (TimeStopManager 교체 없이 동작)
/// </summary>
[DisallowMultipleComponent]
public class HitStopAudioFxBySnapshot : MonoBehaviour
{
    [Header("Audio Mixer Snapshots")]
    [SerializeField] private AudioMixerSnapshot normalSnapshot;
    [SerializeField] private AudioMixerSnapshot hitStopSnapshot;

    [Header("Transition (seconds)")]
    [Tooltip("timeScale=0에서도 멈추지 않게 즉시 적용하려면 0 권장.")]
    [SerializeField] private float hitStopTransitionTime = 0f;

    [Tooltip("복귀는 짧게 페이드 주고 싶으면 0.02~0.1 정도.")]
    [SerializeField] private float normalTransitionTime = 0.05f;

    [Header("Detect HitStop by Time.timeScale")]
    [Tooltip("Time.timeScale이 이 값 이하이면 '시간정지'로 간주.")]
    [SerializeField, Range(0f, 0.1f)] private float timeScaleThreshold = 0.0001f;

    [Tooltip("true면 Time.timeScale을 감시해서 자동 적용(추천).")]
    [SerializeField] private bool autoDetectByTimeScale = true;

    [Header("Optional: Manual Override")]
    [Tooltip("자동 감지와 별개로, 수동 트리거가 걸려있는 동안은 히트스톱 효과를 유지.")]
    [SerializeField] private bool allowManualHold = true;

    private bool _applied;
    private int _manualHoldCount;

    private void OnEnable()
    {
        // 시작 상태 동기화
        if (autoDetectByTimeScale)
            SyncByTimeScale();
        else
            ApplyNormalIfNeeded();
    }

    private void Update()
    {
        if (!autoDetectByTimeScale) return;
        SyncByTimeScale();
    }

    private void SyncByTimeScale()
    {
        bool isTimeStopped = Time.timeScale <= timeScaleThreshold;
        bool manualHold = allowManualHold && _manualHoldCount > 0;

        if (isTimeStopped || manualHold)
            ApplyHitStopIfNeeded();
        else
            ApplyNormalIfNeeded();
    }

    private void ApplyHitStopIfNeeded()
    {
        if (_applied) return;
        if (hitStopSnapshot == null) return;

        // timeScale=0이면 transitionTime>0이 “멈춘 것처럼” 느껴질 수 있어 0 권장.
        hitStopSnapshot.TransitionTo(Mathf.Max(0f, hitStopTransitionTime));
        _applied = true;
    }

    private void ApplyNormalIfNeeded()
    {
        if (!_applied) return;
        if (normalSnapshot == null) return;

        normalSnapshot.TransitionTo(Mathf.Max(0f, normalTransitionTime));
        _applied = false;
    }

    // -------------------------
    // (선택) 수동 제어 API
    // TimeStopManager에서 한 줄 호출로 더 확실히 묶고 싶을 때 사용
    // -------------------------

    /// <summary>히트스톱 효과를 강제로 유지 시작(카운트 방식).</summary>
    public void ManualHoldBegin()
    {
        if (!allowManualHold) return;
        _manualHoldCount++;
        ApplyHitStopIfNeeded();
    }

    /// <summary>히트스톱 효과 강제 유지 종료.</summary>
    public void ManualHoldEnd()
    {
        if (!allowManualHold) return;
        _manualHoldCount = Mathf.Max(0, _manualHoldCount - 1);
        if (autoDetectByTimeScale)
            SyncByTimeScale();
        else if (_manualHoldCount == 0)
            ApplyNormalIfNeeded();
    }
}
