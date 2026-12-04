using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어 한 명의 키 입력을 받아 기록하고, 가드·기술 발동·후속타 예약을 결정한다. (스틱맨 프리팹)
public class InputManager : MonoBehaviour
{
    // 시간 단위는 FixedUpdate 프레임(50Hz)
    private const int ChordFrames = 3;   // 이 안에 눌린 버튼은 동시 입력으로 본다.
    private const int BufferFrames = 10; // 지금 못 나가는 기술을 이만큼 기다려 준다.
    private const int GuardDashCost = 330;
    private const int NoFrame = -1000;

    private const string GuardDash = "GuardDash";

    private static readonly int MoveTag = Animator.StringToHash("Move");
    private static readonly int GuardTag = Animator.StringToHash("Guard");

    private readonly CommandBuffer history = new CommandBuffer();

    private PlayerManager players;
    private Animator animator;
    private InputActionMap actionMap;
    private int playerIndex = -1;

    private InputState held;
    private int frame;
    private bool frozen;     // 상점·일시정지: 아무것도 처리하지 않는다.
    private bool ignoring;   // 라운드 시작·종료 연출: 입력만 무시하고 동작은 마저 끝낸다.
    private bool burstRequested;
    private int triggerFrame = NoFrame;
    private int weakPressFrame = NoFrame;
    private int strongPressFrame = NoFrame;

    private Skill queued;        // 지금 동작이 끝나면 이어서 낼 기술
    private int queuedFromState; // 예약할 때의 애니메이터 상태
    private int playedRenderFrame = -1;

    public int Frame => frame;

    private bool ShieldHeld => !ignoring && (held & InputState.Shield) != 0;

    public void Bind(PlayerManager owner, int index, InputActionMap map)
    {
        players = owner;
        playerIndex = index;
        animator = GetComponent<Animator>();
        actionMap = map;

        foreach (InputAction action in actionMap)
        {
            action.performed += OnPerformed;
            action.canceled += OnCanceled;
        }
    }

    private void OnDestroy()
    {
        if (actionMap == null) return;

        foreach (InputAction action in actionMap)
        {
            action.performed -= OnPerformed;
            action.canceled -= OnCanceled;
        }
    }

    // ===== 잠금 =====

    public void SetLock(bool freeze, bool ignore)
    {
        bool wasBlocked = frozen || ignoring;
        frozen = freeze;
        ignoring = ignore;
        bool blocked = frozen || ignoring;
        if (blocked == wasBlocked) return;

        burstRequested = false;
        triggerFrame = NoFrame;
        queued = null;

        history.Clear();
        if (!blocked) history.Record(held & InputStates.Directions, frame);
    }

    public void ResetForRound()
    {
        queued = null;
        burstRequested = false;
        triggerFrame = NoFrame;
        weakPressFrame = NoFrame;
        strongPressFrame = NoFrame;
        history.Clear();
    }

    // 피격 등으로 동작이 끊기면 예약해 둔 후속타를 버린다.
    public void CancelQueued()
    {
        queued = null;
    }

    // since 프레임 이후에 약공격과 강공격을 모두 눌렀는지 (잡기 풀기)
    public bool PressedBothAttacksSince(int since)
    {
        return weakPressFrame >= since && strongPressFrame >= since;
    }

    // ===== 키 입력 =====

    private void OnPerformed(InputAction.CallbackContext context)
    {
        if (!Enum.TryParse(context.action.name, out InputState key)) return;

        held |= key;
        if (key == InputState.weekAttack) weakPressFrame = frame;
        if (key == InputState.StrongAttack) strongPressFrame = frame;
        if (frozen || ignoring) return;

        history.Record(held, frame);

        if (key == InputState.Burst)
        {
            burstRequested = true;
            return;
        }

        bool button = (key & InputStates.Buttons) != 0;
        // 방어를 누른 채 좌우를 누르는 것(가드 대시)도 판정을 시작한다.
        bool dash = (key & (InputState.Left | InputState.Right)) != 0 && (held & InputState.Shield) != 0;
        if (button || dash) Trigger();
    }

    private void OnCanceled(InputAction.CallbackContext context)
    {
        if (!Enum.TryParse(context.action.name, out InputState key)) return;

        held &= ~key;
        if (!frozen && !ignoring) history.Record(held, frame);
    }

    private void Trigger()
    {
        // 동시 입력을 기다리는 중이면 처음 누른 시점을 유지한다.
        if (triggerFrame == NoFrame || frame - triggerFrame >= ChordFrames) triggerFrame = frame;
    }

    // ===== 처리 =====

    private void FixedUpdate()
    {
        frame++;
        if (frozen || playerIndex < 0) return;

        animator.SetBool("IsControl", false);

        StartGuard();

        if (burstRequested)
        {
            burstRequested = false;
            StartBurst();
            return;
        }

        StartTriggeredSkill();

        // 방금 새 동작을 지시했다면 애니메이터가 반영할 때까지 이전 상태를 보고 판단하지 않는다.
        if (playedRenderFrame == Time.frameCount) return;

        FinishAnimation();
        ReleaseGuard();
    }

    private void StartGuard()
    {
        if (!ShieldHeld || !players.CanControl(playerIndex) || players.GetGuardGage(playerIndex) <= 0) return;

        AnimatorStateInfo state = UpcomingState();
        bool crouching = state.IsName("Crouch");
        if (!crouching && !state.IsName("Idle") && !state.IsName("Run")) return;

        animator.SetBool("NowAttack", true);
        animator.Play(crouching ? "Crouch_Guard" : "Guard");
    }

    private void StartBurst()
    {
        if (!players.TryBurst(playerIndex)) return;

        queued = null;
        triggerFrame = NoFrame;
        history.Consume(held, frame);
        animator.CrossFade("Burst", 0.1f);
        playedRenderFrame = Time.frameCount;
    }

    private void StartTriggeredSkill()
    {
        if (triggerFrame == NoFrame) return;

        int age = frame - triggerFrame;
        if (age < ChordFrames) return;
        if (TryStartSkill() || age >= BufferFrames) triggerFrame = NoFrame;
    }

    private bool TryStartSkill()
    {
        bool canControl = players.CanControl(playerIndex);
        bool guardStunned = players.IsGuardStunned(playerIndex);
        if (!canControl && !guardStunned) return false;

        AnimatorStateInfo state = UpcomingState();
        Skill skill = CommandMatcher.Select(players.GetUnlockedSkills(playerIndex), state, history, triggerFrame,
            // 가드 경직 중에는 가드 대시로만 빠져나올 수 있다.
            s => (canControl || s.skillName == GuardDash) && players.CanAfford(playerIndex, s));
        if (skill == null) return false;

        history.Consume(held, frame);

        if (state.tagHash == MoveTag)
        {
            Execute(skill, true);
        }
        else if (queued == null)
        {
            queued = skill;
            queuedFromState = state.fullPathHash;
        }
        return true;
    }

    private void Execute(Skill skill, bool blend)
    {
        if (skill.UsesUltimate && !players.TryConsumeUltimateAndActivate(playerIndex)) return;

        if (skill.skillName == GuardDash)
        {
            players.SetGuardGage(playerIndex, players.GetGuardGage(playerIndex) - GuardDashCost);
            players.EndGuardStun(playerIndex);
        }

        if (blend) animator.CrossFade(skill.skillName, 0.1f);
        else animator.Play(skill.skillName);
        playedRenderFrame = Time.frameCount;
    }

    // 동작이 끝나면 예약한 후속타를 내거나 대기 상태로 돌려보낸다.
    private void FinishAnimation()
    {
        if (animator.IsInTransition(0)) return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (queued != null && state.fullPathHash != queuedFromState) queued = null;

        if (state.tagHash == GuardTag)
        {
            // 가드 중에 예약되는 것은 가드 대시뿐이며 바로 나간다.
            if (queued != null) ExecuteQueued();
            return;
        }

        // 경직·넉다운·가드 브레이크 중의 상태 전환은 PlayerManager 가 맡는다.
        if (!players.CanControl(playerIndex)) return;
        if (state.tagHash == MoveTag || state.normalizedTime < 1f) return;

        if (queued != null)
        {
            ExecuteQueued();
        }
        else
        {
            animator.SetBool("NowAttack", false);
            animator.SetTrigger("AttackEnded");
        }
    }

    private void ExecuteQueued()
    {
        Skill skill = queued;
        queued = null;
        Execute(skill, false);
    }

    private void ReleaseGuard()
    {
        if (playedRenderFrame == Time.frameCount) return;
        if (ShieldHeld || players.IsGuardStunned(playerIndex)) return;
        if (animator.GetCurrentAnimatorStateInfo(0).tagHash != GuardTag) return;

        animator.SetBool("NowAttack", false);
        animator.SetTrigger("AttackEnded");
    }

    // 전환 중이면 도착할 상태를 기준으로 판단한다. (막 시작한 기술을 다른 기술이 덮어쓰지 않게)
    private AnimatorStateInfo UpcomingState()
    {
        return animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);
    }

    // ===== 애니메이션 이벤트 (클립이 이름으로 호출한다) =====

    public void DisableControl()
    {
        animator.SetBool("NowAttack", true);
    }

    // 여러 클립의 끝에 걸려 있어 남겨 둔다. 동작 종료는 FinishAnimation 이 처리한다.
    public void EnableControl()
    {
    }
}
