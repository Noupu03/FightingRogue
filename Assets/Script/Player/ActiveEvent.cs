using System.Collections;
using UnityEditor.Rendering.LookDev;
using UnityEngine;
public class ActiveEvent : MonoBehaviour
{
    private TimeStopManager timeStopManager;

    public Transform target;      // 중심점이 될 플레이어
    public Transform camera;
    public float distance = 5.0f; // 플레이어와의 거리 (반지름)
    public float height = 2.0f;   // 카메라의 높이
    public float duration = 2.0f; // 한 바퀴 도는 데 걸리는 시간



    // 외부(예: 애니메이션 이벤트)에서 호출할 함수

    void OnEnable()
    {
        timeStopManager = FindAnyObjectByType<TimeStopManager>();
        camera = FindAnyObjectByType<CameraShake>().transform;
    }
    private void UpdatePosition(float angle)
    {
        float x = target.position.x + Mathf.Cos(angle) * distance;
        float z = target.position.z + Mathf.Sin(angle) * distance;
        camera.transform.position = new Vector3(x, target.position.y + height, z);
        camera.transform.LookAt(target);
    }
    public void StartOrbit()
    {
        StartCoroutine(OrbitRoutine());
    }

    private IEnumerator OrbitRoutine()
    {
        float elapsedTime = 0f;
        target = GameObject.Find("P1").transform;
        Debug.Log(target);
        // 현재 위치에서 시작하지 않고, 0도 지점부터 시작하게 하려면 
        // 초기 각도를 계산하거나 0으로 설정합니다.
        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            // 0에서 1 사이의 진행률 (0% -> 100%)
            float progress = elapsedTime / duration;

            // 진행률을 각도(라디안)로 변환 (0 ~ 2π)
            float angle = progress * Mathf.PI * 2f;

            // 원형 위치 계산
            float x = target.position.x + Mathf.Cos(angle) * distance;
            float z = target.position.z + Mathf.Sin(angle) * distance;
            float y = target.position.y + height;

            // 위치 적용
            camera.position = new Vector3(x, y, z);

            // 항상 플레이어를 바라보게 설정
            camera.LookAt(target.position + Vector3.up * 1f); // 약간 위쪽(머리)을 보게 보정

            yield return new WaitForSecondsRealtime(Time.unscaledDeltaTime);
        }
        // 3. 흔들림 종료 후 원래 위치로 부드럽게 복귀
        float recoveryElapsed = 0f;
        float recoveryDuration = 0.1f; // 복귀에 걸리는 시간
        // 마지막 위치 정확히 고정 (360도 지점)
        UpdatePosition(0f);
        Debug.Log("한 바퀴 회전 완료!");

            camera.transform.localPosition = new Vector3(0,0,0);

        
    }

    public void ActiveTimeStop(int Damage)
    {
        //StartOrbit();
        timeStopManager.StartHitStop(Damage);
    }

}
