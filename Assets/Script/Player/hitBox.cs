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

        // 나머지 로직은 전부 PlayerManager로 위임
        playerManager.HandleHitboxCollision(this, victimIndex, attackerIndex, transform.position.x);
    }

    // ===== Player Index Helper =====
    private int GetPlayerIndexByName(string playerName)
    {
        if (playerName == "P1") return 0;
        if (playerName == "P2") return 1;
        return -1;
    }
}
