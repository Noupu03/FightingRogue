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
    [SerializeField] private bool moveEnabled = false;
    [SerializeField, Range(0f, 360f)] public float angleDeg = 0f;
    [SerializeField] private float strength = 0f;

    [Header("Rule")]
    [SerializeField] private string moveSkillTagName = "MoveSkill";
    [SerializeField] private bool useFacingFlip = true;

    [Header("End Behavior")]
    [SerializeField] private bool stopVelocityOnExit = true;   // 이동기 종료 시 속도 0
    [SerializeField] private bool stopAngularOnExit = true;    // 회전도 0(원하면)

    private Rigidbody2D rb;
    private Animator animator;

    private int moveSkillTagHash;

    // ===== 상태 추적 =====
    private int lastStateHash = 0;
    private bool prevMoveEnabled = false;

    // MoveSkill 진입/이탈 감지용
    private bool prevInMoveSkill = false;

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

        // ===== MoveSkill 종료(태그 이탈) 감지 =====
        if (prevInMoveSkill && !inMoveSkill)
        {
            // 이동기 종료 시 운동에너지(속도) 초기화
            StopMotionOnExit();

            // 추적값 초기화
            lastStateHash = 0;
            prevMoveEnabled = false;
            prevInMoveSkill = false;
            return;
        }

        prevInMoveSkill = inMoveSkill;

        if (!inMoveSkill)
        {
            // MoveSkill 밖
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

        // moveEnabled가 false -> true로 바뀌는 순간마다 Apply
        if (moveEnabled && !prevMoveEnabled)
        {
            ApplyMove();
        }

        // (옵션) moveEnabled가 true -> false로 꺼지는 순간에도 정지시키고 싶으면
        // if (!moveEnabled && prevMoveEnabled) StopMotionOnExit();

        prevMoveEnabled = moveEnabled;
    }

    private void StopMotionOnExit()
    {
        if (!stopVelocityOnExit && !stopAngularOnExit) return;

        if (stopVelocityOnExit)
            rb.linearVelocity = Vector2.zero;

        if (stopAngularOnExit)
            rb.angularVelocity = 0f;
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
