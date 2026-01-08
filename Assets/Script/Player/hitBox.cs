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

    //송성현 수정함 : ===== 넉다운(강제다운)용 추가 =====
    public bool isKnockDownSkill = false; // true면 조건2로 처리(히트스턴 후 넉다운)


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

            // 송성현 추가함: 피격 연출 요청(조작불가 통제는 PlayerManager가 전담)
            playerManager.RequestHit(1, hit_stiffness, hitKnockBack, transform.position.x, isKnockDownSkill);
        }
    }
}