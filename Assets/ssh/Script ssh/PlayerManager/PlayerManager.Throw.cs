using System.Collections;
using UnityEngine;

// 잡기: 잡기 시도가 닿으면 가드와 상관없이 붙잡는다.
// 잡힌 쪽은 짧은 시간 안에 약공격과 강공격을 함께 눌러 풀 수 있다.
public partial class PlayerManager
{
    private const string ThrowTryState = "Throw_Try";
    private const string ThrowSuccessState = "Throw_Success";
    private const string ThrowBreakState = "Throw_Break";

    private const float ThrowImpactSeconds = 0.3f;   // Throw_Success 에서 내리치는 시점
    private const float ThrowRecoverSeconds = 0.2f;
    private const float ThrowBreakSeconds = 0.65f;   // Throw_Break 클립 길이
    private const int EscapeLeadFrames = 5;          // 거의 동시에 잡기를 시도한 입력도 풀기로 본다.
    private const float ThrowCatchFrom = 0.7f;       // Throw_Try 에서 팔을 다 뻗는 시점(정규화 시간)
    private const float ThrowReachBehind = 0.3f;     // 겹쳐 선 상대
    private const float ThrowReachHeight = 1f;

    [Header("잡기")]
    [SerializeField] private float throwReach = 1.7f; // 앞쪽으로 잡을 수 있는 거리
    [SerializeField] private int throwDamage = 120;
    [SerializeField] private float throwEscapeSeconds = 0.35f;
    [SerializeField] private float throwHoldDistance = 1f;
    [SerializeField] private float throwKnockBack = 20f;
    [SerializeField] private float throwBreakPush = 8f;

    // Throw_Try 클립은 판정 오브젝트만 켜고 충돌체는 켜지 않아서, 닿았는지는 거리로 본다.
    private void CheckThrow(PlayerState attacker)
    {
        if (attacker.reaction != Reaction.None) return;

        Animator animator = attacker.animator;
        AnimatorStateInfo state = animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName(ThrowTryState) || state.normalizedTime < ThrowCatchFrom) return;

        PlayerState victim = Opponent(attacker);
        Vector3 offset = victim.transform.position - attacker.transform.position;
        float ahead = offset.x * attacker.Facing;
        if (ahead < -ThrowReachBehind || ahead > throwReach || Mathf.Abs(offset.y) > ThrowReachHeight) return;

        TryGrab(attacker, victim);
    }

    private void TryGrab(PlayerState attacker, PlayerState victim)
    {
        // 맞는 중이거나 쓰러진 상대, 공중의 상대는 잡지 못한다.
        if (victim.reaction != Reaction.None || !victim.isGrounded) return;

        // 잡기 시도가 막 끝나 대기로 돌아가려던 참이면 취소한다.
        attacker.animator.ResetTrigger("AttackEnded");

        StartReaction(victim, Reaction.Grabbed, null);
        victim.SetHurtBoxes(false);
        StartReaction(attacker, Reaction.Throwing, ThrowRoutine(attacker, victim));
    }

    private IEnumerator ThrowRoutine(PlayerState attacker, PlayerState victim)
    {
        float facing = attacker.Facing;
        Hold(attacker, victim, facing);

        attacker.animator.SetBool("NowAttack", true);
        victim.animator.SetBool("NowAttack", true);
        victim.animator.CrossFade("Grabbed", 0.05f);

        int since = victim.input.Frame - EscapeLeadFrames;
        for (float time = 0f; time < throwEscapeSeconds; time += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            if (!victim.input.PressedBothAttacksSince(since)) continue;

            // 풀기: 서로 밀려난다.
            attacker.animator.CrossFade(ThrowBreakState, 0.02f);
            victim.animator.CrossFade(ThrowBreakState, 0.02f);
            attacker.rb.linearVelocity = new Vector2(-facing * throwBreakPush, 0f);
            victim.rb.linearVelocity = new Vector2(facing * throwBreakPush, 0f);
            PlayThrowEffect(attacker, victim, ParticleManager.VfxId.Guard);

            yield return new WaitForSeconds(ThrowBreakSeconds);

            ReleaseGrabbed(victim);
            FinishReaction(attacker);
            ReturnToNeutral(attacker);
            yield break;
        }

        attacker.animator.CrossFade(ThrowSuccessState, 0.05f);
        yield return new WaitForSeconds(ThrowImpactSeconds);

        Damage(victim, throwDamage);
        GainFromHit(attacker.index, victim.index, throwDamage);
        ComboChanged?.Invoke(attacker.index, 1, true);
        PlayThrowEffect(attacker, victim, ParticleManager.VfxId.HitSpark);
        TimeStopManager.Current?.StartHitStop(throwDamage, 0.1f);

        FinishReaction(victim);
        StartKnockDown(victim, throwKnockBack, facing, 1f, 0.6f);

        yield return new WaitForSeconds(ThrowRecoverSeconds);

        FinishReaction(attacker);
        ReturnToNeutral(attacker);
    }

    // 상대를 앞에 세운다. 벽에 막히면 잡은 쪽이 물러난다.
    private void Hold(PlayerState attacker, PlayerState victim, float facing)
    {
        attacker.rb.linearVelocity = Vector2.zero;
        victim.rb.linearVelocity = Vector2.zero;

        Vector3 position = attacker.transform.position;
        Vector2 origin = (Vector2)position + wallCheckOffset;
        const float bodyHalfWidth = 0.4f;
        RaycastHit2D wall = Physics2D.Raycast(origin, Vector2.right * facing,
            throwHoldDistance + bodyHalfWidth, wallMask);
        if (wall)
        {
            float room = Mathf.Max(0f, wall.distance - bodyHalfWidth);
            position.x -= facing * Mathf.Max(0f, throwHoldDistance - room);
            attacker.transform.position = position;
        }

        victim.transform.position = new Vector3(position.x + facing * throwHoldDistance,
            victim.transform.position.y, victim.transform.position.z);
        victim.Face(-facing);
    }

    private void ReleaseGrabbed(PlayerState victim)
    {
        if (victim.reaction != Reaction.Grabbed) return;

        FinishReaction(victim);
        ReturnToNeutral(victim);
    }

    private static void PlayThrowEffect(PlayerState attacker, PlayerState victim, ParticleManager.VfxId effect)
    {
        ParticleManager particles = ParticleManager.Current;
        if (particles == null) return;

        Vector3 middle = (attacker.transform.position + victim.transform.position) * 0.5f + Vector3.up;
        particles.PlayAtWorld(KeyBindings.Maps[attacker.index], effect, middle, Quaternion.identity);
    }
}
