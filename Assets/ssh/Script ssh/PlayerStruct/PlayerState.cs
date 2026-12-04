using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 조작을 빼앗는 상태. 한 번에 하나만 걸린다.
public enum Reaction
{
    None,
    HitStun,   // 피격 경직
    GuardStun, // 가드 경직
    KnockDown, // 넉다운(일어나는 동작까지)
    Grabbed,   // 잡힘
    Throwing   // 잡는 중
}

// 플레이어 한 명의 대전 상태
public class PlayerState
{
    public int index;
    public Transform transform;
    public Rigidbody2D rb;
    public Animator animator;
    public InputManager input;

    public InputAction up;
    public InputAction down;
    public InputAction left;
    public InputAction right;
    public InputAction jump;

    // 자원
    public float hp;
    public int cost;            // 상점 코스트
    public int ultimateGauge;   // 0~1000
    public int guardGauge;      // 0~1000
    public int guardRegenDelay; // 가드를 푼 뒤 회복이 시작되기까지 센 프레임
    public readonly List<Skill> skills = new List<Skill>();

    // 이동
    public bool isGrounded;
    public bool wasGrounded;
    public bool isJumping;
    public float jumpTimer;
    public bool wallJumpToken;     // 공중에서 벽에 닿으면 한 번 충전
    public int wallDirection;      // -1 왼쪽 벽, +1 오른쪽 벽, 0 없음
    public float wallTokenLock;    // 벽 점프 직후 다시 충전되지 않게 하는 시간
    public float wallBoostTimer;
    public float wallBoostX;

    // 전투
    public Reaction reaction;
    public Coroutine reactionRoutine;
    public float guardBreakTimer;
    public int comboHits;          // 이 플레이어가 연속으로 맞은 횟수
    public Collider2D[] hurtBoxes;

    public bool IsGuardBroken => guardBreakTimer > 0f;
    public bool CanControl => reaction == Reaction.None && !IsGuardBroken;

    // 바라보는 방향: 오른쪽 +1, 왼쪽 -1
    public float Facing => transform.localScale.x < 0f ? -1f : 1f;

    public void Face(float direction)
    {
        if (Mathf.Abs(direction) < 0.01f) return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction);
        transform.localScale = scale;
    }

    public void SetHurtBoxes(bool enabled)
    {
        foreach (Collider2D box in hurtBoxes)
        {
            if (box != null) box.enabled = enabled;
        }
    }
}
