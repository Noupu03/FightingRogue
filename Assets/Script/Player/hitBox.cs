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

    [Header("Damage 기반 스케일(0~1)")]
    [Range(0f, 2f)] private float stiffnessScaleFromDamage = 0.3f; // Damage의 몇 %를 히트스턴으로 쓸지
    [Range(0f, 2f)] private float knockbackScaleFromDamage = 0.3f; // Damage의 몇 %를 넉백으로 쓸지

    void OnEnable()
    {
        boxCollider = GetComponent<BoxCollider2D>();
    }
   void OnTriggerEnter2D(Collider2D other)
    {//송성현 : p1 p2 둘다 적용되게 뜯어고침
        Debug.Log($"{other.transform.parent.name}충돌감지");

        PlayerManager playerManager = FindAnyObjectByType<PlayerManager>();
        if (playerManager == null) return;

        // 피해자(맞은 대상) 인덱스 결정
        string victimName = other.transform.parent.name;
        int victimIndex = -1;
        if (victimName == "P1") victimIndex = 0;
        else if (victimName == "P2") victimIndex = 1;
        else return;

        // 공격자(이 히트박스를 가진 캐릭터) 인덱스 결정
        string attackerName = transform.root.name;
        int attackerIndex = -1;
        if (attackerName == "P1") attackerIndex = 0;
        else if (attackerName == "P2") attackerIndex = 1;

        // 같은 플레이어를 때리는 경우(자기 히트박스 충돌 등) 방지
        if (attackerIndex == victimIndex) return;

        playerManager.SetHp(victimIndex, playerManager.GetHp(victimIndex) - Damage);
        Debug.Log($"체력은 {playerManager.GetHp(victimIndex)}");
        Debug.Log($"{other.name} + 가  + {Damage} + 의 데미지를 입었습니다");

        // ===== Damage 기반으로 실제 적용값 계산 =====
        int appliedStiffness = Mathf.RoundToInt(Damage * stiffnessScaleFromDamage);
        float appliedKnockBack = Damage * knockbackScaleFromDamage;

        // (선택) 0 방지 최소값
        if (appliedStiffness < 1) appliedStiffness = 1;

        // UltimateGauge: 피격, 혹은 공격 적중 시 증가(최대 100)
        playerManager.AddUltimateGauge(victimIndex, 20);//맞는거
        if (attackerIndex >= 0) playerManager.AddUltimateGauge(attackerIndex, 30);//때리는거

        // 피격 연출 요청(조작불가 통제는 PlayerManager가 전담)
        playerManager.RequestHit(victimIndex, appliedStiffness, appliedKnockBack, transform.position.x, isKnockDownSkill);
    }
}