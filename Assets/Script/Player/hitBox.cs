using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class hitBox : MonoBehaviour
{
    private BoxCollider2D boxCollider;

    //아래 4개 건들면 안됨
    public int Damage;
    public int guard_Damage;
    public int guard_stiffness;
    public int hit_stiffness;
    //위에 4개 건들면 안됨
    public float hitKnockBack; //송성현 수정함 : 피격 넉백 강도(임시)

    //송성현 수정함 : 넉다운 스킬인지 아닌지 bool값(애니메이션에 다 넣어야됨.)
    public bool isKnockDownSkill = false; // true면 조건2로 처리(히트스턴 후 넉다운)

    private Coroutine shakeCoroutine;

    Vector3 originalPos = new Vector3(0,0,-10);//카메라 좌표

    // ===== 여기부터: 요청한 6가지 스케일 변수를 hitbox에 public으로 저장 =====

    [Header("Damage의 몇 배를 경직으로 쓸지")]
    [SerializeField] public float stiffnessScaleFromDamage = 0.3f; // Damage의 몇 %를 히트스턴으로 쓸지

    [Header("Damage의 몇 배를 넉백으로 쓸지")]
    [SerializeField] public float knockbackScaleFromDamage = 0.3f; // Damage의 몇 %를 넉백으로 쓸지

    // ===== Guard 규칙 =====
    [Header("Guard: 받는 데미지 스케일")]
    [SerializeField] public float Guard_Damage_Scale = 0.1f;      // 받는 데미지 감소

    [Header("Guard: 데미지 기반 가드 경직 스케일")]
    [SerializeField] public float Guard_Stiff_Scale = 0.6f;       // 데미지에 비례한만큼 가드 경직

    [Header("넉다운 스케일")]
    [SerializeField] public float KnockDownYscale = 0.5f;
    [SerializeField] public float KnockDownXscale = 1f;

    // ===== HitSpark 스팸 방지(너무 짧은 시간 중복 방지) =====
    [Header("HitSpark 최소 간격(초)")]
    [SerializeField] private float hitSparkMinInterval = 0.02f;

    // attacker-victim 쌍별로 마지막 스폰 시간을 기록(겹침 상태에서 같은 프레임 중복 방지)
    private static readonly Dictionary<int, float> lastSparkTimeByPair = new Dictionary<int, float>();

    void OnEnable()
    {
        boxCollider = GetComponent<BoxCollider2D>();
    }

    void OnTriggerEnter2D(Collider2D other)//충돌시
    {
        //송성현 : p1 p2 둘다 적용되게 뜯어고침
        //+복잡해서 피격 함수화해둠
        Transform victimRoot = other.transform.parent;
        if (victimRoot == null) return;

        Debug.Log($"{victimRoot.name}충돌감지");

        PlayerManager playerManager = FindAnyObjectByType<PlayerManager>();
        if (playerManager == null) return;

        // 1) 피해자/공격자 인덱스 결정
        int victimIndex = GetPlayerIndexByName(victimRoot.name);
        if (victimIndex < 0) return;

        int attackerIndex = GetPlayerIndexByName(transform.root.name);

        // 같은 플레이어를 때리는 경우(자기 히트박스 충돌 등) 방지
        if (attackerIndex == victimIndex) return;

        // ===== HitSpark: 충돌 위치에 1회성 이펙트 재생 =====
        TrySpawnHitSpark(attackerIndex, victimIndex, other);

        // 나머지 로직은 전부 PlayerManager로 위임
        playerManager.HandleHitboxCollision(this, victimIndex, attackerIndex, transform.position.x);

        StartCoroutine(HitStop());
        //float shakemagnitude = Mathf.Max(1f,Damage);
        //StartShake(1, 1, 1);
    }



    // ===== Player Index Helper =====
    private int GetPlayerIndexByName(string playerName)
    {
        if (playerName == "P1") return 0;
        if (playerName == "P2") return 1;
        return -1;
    }

    IEnumerator HitStop()
    {
        float hitStopTime = Damage / 300;
        hitStopTime = Mathf.Max(hitStopTime, 0.1f); // 최소 데미지 1 보장
        Time.timeScale = 0.0f;
        yield return new WaitForSecondsRealtime(hitStopTime);
        Time.timeScale = 1.0f;
    }



    public void StartShake(float duration, float magnitude, float smoothTime = 0.05f)
    {
        // 이미 흔들리고 있다면 중지하고 새로 시작 (중첩 방지)
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
        }
        shakeCoroutine = StartCoroutine(Shake(duration, magnitude, smoothTime));
    }

    private IEnumerator Shake(float duration, float magnitude, float smoothTime)
    {
        float elapsed = 0.0f;
        Vector3 currentVelocity = Vector3.zero; // SmoothDamp용 속도 초기화

        while (elapsed < duration)
        {
            // 1. 매 프레임 새로운 무작위 목표 지점 설정
            Vector3 targetPos = originalPos + Random.insideUnitSphere * magnitude;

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
        shakeCoroutine = null;
    }

    private void TrySpawnHitSpark(int attackerIndex, int victimIndex, Collider2D hurtCollider)//이거 하나만 일단 여기에 넣어둠..
    {
        ParticleManager particleManager = FindAnyObjectByType<ParticleManager>();
        if (particleManager == null) return;

        if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null) return;
        if (hurtCollider == null) return;

        // attacker-victim 쌍 키 생성(0~1 두명만이라면 간단히 2비트로도 충분)
        int pairKey = (attackerIndex << 8) | (victimIndex & 0xFF);

        float now = Time.time;
        if (lastSparkTimeByPair.TryGetValue(pairKey, out float lastTime))
        {
            if (now - lastTime < hitSparkMinInterval)
                return;
        }

        lastSparkTimeByPair[pairKey] = now;

        string attackerWho = (attackerIndex == 0) ? "P1" : "P2";

        // 공격 콜라이더(boxCollider)와 피격 콜라이더(hurtCollider)의 근접점으로 스폰
        particleManager.PlayAtCollision(
            attackerWho,
            ParticleManager.VfxId.HitSpark,
            boxCollider,
            hurtCollider,
            0f
        );
    }
}

