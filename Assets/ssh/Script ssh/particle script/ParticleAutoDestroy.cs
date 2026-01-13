// ==============================
// ParticleAutoDestroy.cs -> 각 파티클마다 넣어야함
// ==============================
using System.Collections;
using UnityEngine;

public class ParticleAutoDestroy : MonoBehaviour
{
    private ParticleSystem[] systems;
    private bool stopRequested;

    private void Awake()
    {
        // 자신 + 자식 포함
        systems = GetComponentsInChildren<ParticleSystem>(true);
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
