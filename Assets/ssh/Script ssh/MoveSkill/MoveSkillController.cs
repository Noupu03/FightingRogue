using UnityEngine;

// ==============================
// MoveSkillControl.cs
// - 스틱맨 프리팹에 1개만 붙여두는 이동기 컨트롤러
// - "MoveSkill" 태그 애니메이션 상태에서만 이동기 물리 이동 적용
// - 이동 중 입력 불가(캔슬 불가): PlayerManager의 isControlAble을 false로 강제
// - 애니메이션 클립에서 각도/세기(Strength) 값을 바꿀 수 있도록 public 필드로 노출
//   -> Animation Window에서 이 컴포넌트의 angleDeg, strength 등을 키프레임으로 조정 가능
// ==============================
public class MoveSkillControl : MonoBehaviour
{
    [Header("MoveSkill Params (Animation Clip에서 조절)")]
    [SerializeField] public bool moveEnabled = false;
    [SerializeField, Range(0f, 360f)] public float angleDeg = 0f;
    [SerializeField] public float strength = 0f;

    [Header("Rule")]
    [SerializeField] private string moveSkillTagName = "MoveSkill";
    [SerializeField] private bool useFacingFlip = true;

    private Rigidbody2D rb;
    private Animator animator;

    private int moveSkillTagHash;

    // ===== 상태 추적 =====
    private int lastStateHash = 0;
    private bool prevMoveEnabled = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        moveSkillTagHash = Animator.StringToHash(moveSkillTagName);
    }

    private void FixedUpdate()
    {
        if (animator == null || rb == null) return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        bool inMoveSkill = state.tagHash == moveSkillTagHash;

        if (!inMoveSkill)
        {
            // MoveSkill 밖으로 나가면 추적값 초기화
            lastStateHash = 0;
            prevMoveEnabled = false;
            return;
        }

        // 이동기 중: 입력 차단(Animator 기준)
        animator.SetBool("IsControl", false);

        // 같은 MoveSkill 태그라도 "state가 바뀌면" 새 이동기로 간주
        int curStateHash = state.fullPathHash;
        if (lastStateHash != curStateHash)
        {
            lastStateHash = curStateHash;
            prevMoveEnabled = false;
        }

        // 핵심: moveEnabled가 false -> true로 바뀌는 순간마다 Apply
        if (moveEnabled && !prevMoveEnabled)
        {
            ApplyMove();
        }

        prevMoveEnabled = moveEnabled;
    }

    private void ApplyMove()
    {
        float ang = angleDeg;

        if (useFacingFlip && transform.localScale.x < 0f)
        {
            ang = 180f - ang;
        }

        float rad = ang * Mathf.Deg2Rad;

        Vector2 v = new Vector2(
            Mathf.Cos(rad) * strength,
            Mathf.Sin(rad) * strength
        );

        rb.linearVelocity = v;
    }
}
