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

    [Header("Damage의 몇 배를 경직으로 쓸지")]
    [SerializeField] [Range(0f, 2f)] private float stiffnessScaleFromDamage = 0.3f; // Damage의 몇 %를 히트스턴으로 쓸지
    [Header("Damage의 몇 배를 넉백으로 쓸지")]
    [SerializeField] [Range(0f, 2f)] private float knockbackScaleFromDamage = 0.3f; // Damage의 몇 %를 넉백으로 쓸지

    // ===== Guard 규칙 =====
    private const float Guard_Damage_Scale = 0.1f;      // 받는 데미지 감소
    private const float Guard_Stiff_Scale = 0.6f;       // 데미지에 비례한만큼 가드 경직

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

        // 2) Guard 판정 → 가드면 여기서 끝
        if (playerManager.IsVictimGuarding(victimIndex))
        {
            ApplyGuardHit(playerManager, victimIndex, attackerIndex);
            return;
        }

        // 3) 일반 피격 처리
        ApplyNormalHit(playerManager, victimIndex, attackerIndex);
    }

    // ===== Player Index Helper =====
    private int GetPlayerIndexByName(string playerName)
    {
        if (playerName == "P1") return 0;
        if (playerName == "P2") return 1;
        return -1;
    }

    // ===== 가드중 피격 로직 =====
    private void ApplyGuardHit(PlayerManager playerManager, int victimIndex, int attackerIndex)
    {
        // ===== 가드 데미지(10%) =====
        int guardedDamage = Mathf.RoundToInt(Damage * Guard_Damage_Scale);
        if (guardedDamage < 1) guardedDamage = 1;

        playerManager.SetHp(victimIndex, playerManager.GetHp(victimIndex) - guardedDamage);

        // ===== 가드 경직(데미지의 30%) =====
        int appliedGuardStiffness = Mathf.RoundToInt(Damage * Guard_Stiff_Scale);
        if (appliedGuardStiffness < 1) appliedGuardStiffness = 1;

        // UltimateGauge: 피격, 혹은 공격 적중 시 증가(최대 100)
        playerManager.AddUltimateGauge(victimIndex, 20);//맞는거
        if (attackerIndex >= 0) playerManager.AddUltimateGauge(attackerIndex, 30);//때리는거

        // ===== 가드 경직 요청: 경직 시간 동안 컨트롤 불가 =====
        playerManager.RequestGuardStiffness(victimIndex, appliedGuardStiffness);

        Debug.Log($"[GUARD] 데미지 {guardedDamage}, 가드경직 {appliedGuardStiffness}");
    }

    // ===== 일반 피격 로직=====
    private void ApplyNormalHit(PlayerManager playerManager, int victimIndex, int attackerIndex)
    {
        // ===== Damage 기반으로 실제 적용값 계산 =====
        int appliedStiffness = Mathf.RoundToInt(Damage * stiffnessScaleFromDamage);
        float appliedKnockBack = Damage * knockbackScaleFromDamage;

        // (선택) 0 방지 최소값
        if (appliedStiffness < 1) appliedStiffness = 1;

        playerManager.SetHp(victimIndex, playerManager.GetHp(victimIndex) - Damage);
        Debug.Log($"체력은 {playerManager.GetHp(victimIndex)}");
        Debug.Log($"{victimIndex} + 가  + {Damage} + 의 데미지를 입었습니다");

        // UltimateGauge: 피격, 혹은 공격 적중 시 증가(최대 100)
        playerManager.AddUltimateGauge(victimIndex, 20);//맞는거
        if (attackerIndex >= 0) playerManager.AddUltimateGauge(attackerIndex, 30);//때리는거

        // 피격 연출 요청(조작불가 통제는 PlayerManager가 전담)
        playerManager.RequestHit(victimIndex, appliedStiffness, appliedKnockBack, transform.position.x, isKnockDownSkill);
    }

}