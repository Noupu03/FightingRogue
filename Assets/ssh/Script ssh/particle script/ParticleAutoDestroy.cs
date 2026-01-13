// ParticleAutoDestroy.cs -> 각 파티클마다 넣어야함
using System.Collections;
using UnityEngine;

public class ParticleAutoDestroy : MonoBehaviour
{
    private ParticleSystem[] systems;
    private bool stopRequested;

    // ===== 추가: 1회성(Non-loop) 파티클 자동 정리 옵션 =====
    [SerializeField] private bool autoDestroyWhenFinished = true;

    private void Awake()
    {
        // 자신 + 자식 포함
        systems = GetComponentsInChildren<ParticleSystem>(true);

        // ===== 추가: Stop 요청이 없어도(=1회성 스파크) 자연 소멸 시 자동 파괴 =====
        if (autoDestroyWhenFinished)
            StartCoroutine(AutoDestroyWhenAllDead_IfNonLoop());
    }

    // ParticleManager가 호출
    public void RequestStop()
    {
        if (stopRequested)
            return;

        stopRequested = true;

        if (systems == null || systems.Length == 0)
        {
            Destroy(gameObject);
            return;
        }

        // 1) 새 파티클 생성 중지
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null)
                continue;

            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // 2) 전부 죽을 때까지 감시
        StartCoroutine(WaitUntilAllDead());
    }

    // ===== 추가: Non-loop 파티클은 Stop 요청 없이도 끝나면 제거 =====
    private IEnumerator AutoDestroyWhenAllDead_IfNonLoop()
    {
        // 루프 파티클이면 여기서 자동 제거하면 안 됨(계속 살아있음)
        if (systems == null || systems.Length == 0)
            yield break;

        bool anyLoop = false;
        for (int i = 0; i < systems.Length; i++)
        {
            ParticleSystem ps = systems[i];
            if (ps == null)
                continue;

            var main = ps.main;
            if (main.loop)
            {
                anyLoop = true;
                break;
            }
        }

        // 루프면 Stop(RequestStop)로만 정리
        if (anyLoop)
            yield break;

        // Non-loop: 자연 소멸까지 대기 후 제거
        while (true)
        {
            if (stopRequested)
                yield break;

            bool anyAlive = false;

            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                if (ps.IsAlive(true))
                {
                    anyAlive = true;
                    break;
                }
            }

            if (!anyAlive)
                break;

            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator WaitUntilAllDead()
    {
        // IsAlive(true) : 자식 포함
        while (true)
        {
            bool anyAlive = false;

            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                if (ps.IsAlive(true))
                {
                    anyAlive = true;
                    break;
                }
            }

            if (!anyAlive)
                break;

            yield return null;
        }

        Destroy(gameObject);
    }
}
