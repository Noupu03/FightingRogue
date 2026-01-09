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
    {
        Debug.Log($"{other.transform.parent.name}충돌감지");

        if (other.transform.parent.name == "P2")
        {
            PlayerManager playerManager = FindAnyObjectByType<PlayerManager>();
            if (playerManager == null) return;

            playerManager.SetHp(1, playerManager.GetHp(1) - Damage);
            Debug.Log($"체력은 {playerManager.GetHp(1)}");
            Debug.Log($"{other.name} + 가  + {Damage} + 의 데미지를 입었습니다");

            // ===== Damage 기반으로 실제 적용값 계산 =====
            int appliedStiffness = Mathf.RoundToInt(Damage * stiffnessScaleFromDamage);
            float appliedKnockBack = Damage * knockbackScaleFromDamage;

            // (선택) 0 방지 최소값
            if (appliedStiffness < 1) appliedStiffness = 1;

            // 피격 연출 요청(조작불가 통제는 PlayerManager가 전담)
            playerManager.RequestHit(1, appliedStiffness, appliedKnockBack,transform.position.x,isKnockDownSkill);
        }
    }
}