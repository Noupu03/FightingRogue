using System;
using UnityEngine;
using System.Collections;
public class CameraShake : MonoBehaviour
{
    public int durationCorrection;
    public int magnitudeCorrection;
    public int smoothTimeCorrection;

    public float minimumDurationl;
    public float magnitudeDurationl;
    public float smoothTimeDurationl;

    Vector3 originalPos = new Vector3(0, 0, -10);//카메라 좌표

    public void StartShake(float duration, float magnitude, float smoothTime = 0.05f)
    {
        duration = Math.Max(duration / durationCorrection, minimumDurationl);
        magnitude = Math.Max(magnitude / magnitudeCorrection, magnitudeDurationl);
        smoothTime = Math.Max(smoothTime / smoothTimeCorrection, smoothTimeDurationl);
        StartCoroutine(Shake(duration, magnitude, smoothTime));
    }

    //duration 지속시간 magnitude 얼마나 크게 흔드느냐 smoothTime 얼마나 부드럽게
    private IEnumerator Shake(float duration, float magnitude, float smoothTime)
    {
        Debug.Log($"지속시간{duration}, 흔드느냐{magnitude}, 부드럽게{smoothTime}");
        float elapsed = 0.0f;
        Vector3 currentVelocity = Vector3.zero; // SmoothDamp용 속도 초기화
        while (elapsed < duration)
        {
            // 1. 매 프레임 새로운 무작위 목표 지점 설정
            Vector3 targetPos = originalPos + UnityEngine.Random.insideUnitSphere * magnitude;

            // 2. SmoothDamp로 부드럽게 이동
            transform.localPosition = Vector3.SmoothDamp(transform.localPosition, targetPos, ref currentVelocity, smoothTime);

            elapsed += Time.deltaTime;
            yield return null; // 다음 프레임까지 대기
        }

        // 3. 흔들림 종료 후 원래 위치로 부드럽게 복귀
        float recoveryElapsed = 0f;
        float recoveryDuration = 0.1f; // 복귀에 걸리는 시간

        while (recoveryElapsed < recoveryDuration)
        {
            transform.localPosition = Vector3.SmoothDamp(transform.localPosition, originalPos, ref currentVelocity, smoothTime);
            recoveryElapsed += Time.deltaTime;
            yield return null;
        }

        transform.localPosition = originalPos;
    }
}
