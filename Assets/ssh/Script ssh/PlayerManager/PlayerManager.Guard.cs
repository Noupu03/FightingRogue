using System.Collections;
using UnityEngine;

// 가드, 가드 게이지, 가드 경직, 가드 브레이크
public partial class PlayerManager
{
    private const int GuardRegenDelayFrames = 10;
    private const int GuardRegenPerFrame = 4;
    private const int GuardCostPerStiffness = 10;
    private const float GuardBreakSeconds = 3f;

    public int GetGuardGage(int index)
    {
        return IsValidIndex(index) ? players[index].guardGauge : 0;
    }

    public void SetGuardGage(int index, int value)
    {
        if (IsValidIndex(index)) players[index].guardGauge = Mathf.Clamp(value, 0, MaxGauge);
    }

    public bool IsGuardStunned(int index)
    {
        return IsValidIndex(index) && players[index].reaction == Reaction.GuardStun;
    }

    // 가드 대시로 가드 경직을 끊는다.
    public void EndGuardStun(int index)
    {
        if (IsGuardStunned(index)) EndReaction(players[index]);
    }

    private static bool IsGuarding(PlayerState player)
    {
        AnimatorStateInfo state = player.animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("Guard") || state.IsName("Crouch_Guard");
    }

    private void RecoverGuard(PlayerState player)
    {
        if (player.IsGuardBroken) return;

        if (IsGuarding(player))
        {
            player.guardRegenDelay = 0;
            return;
        }
        if (!player.CanControl) return;

        if (player.guardRegenDelay > GuardRegenDelayFrames)
            SetGuardGage(player.index, player.guardGauge + GuardRegenPerFrame);
        else
            player.guardRegenDelay++;
    }

    private void RequestGuardStiffness(PlayerState player, int stiffness)
    {
        SetGuardGage(player.index, player.guardGauge - stiffness * GuardCostPerStiffness);

        if (player.guardGauge <= 0) StartGuardBreak(player);
        else StartReaction(player, Reaction.GuardStun, GuardStunRoutine(player, stiffness));
    }

    private IEnumerator GuardStunRoutine(PlayerState player, int stiffness)
    {
        player.animator.SetBool("NowAttack", false);
        for (int i = 0; i < stiffness; i++) yield return new WaitForFixedUpdate();

        FinishReaction(player);
        EndCombo(player);
    }

    private void StartGuardBreak(PlayerState player)
    {
        EndReaction(player);
        player.input.CancelQueued();

        player.guardBreakTimer = GuardBreakSeconds;
        player.guardGauge = 0;
        player.guardRegenDelay = 0;
        player.animator.SetBool("NowAttack", false);
        player.animator.CrossFade("GuardBreak", 0f);
    }

    private void TickGuardBreak(PlayerState player)
    {
        if (!player.IsGuardBroken) return;

        player.guardBreakTimer -= Time.deltaTime;
        player.guardGauge = 0;
        player.animator.SetBool("NowAttack", false);
        if (player.IsGuardBroken) return;

        player.guardBreakTimer = 0f;
        player.guardRegenDelay = 0;
        if (player.reaction == Reaction.None) player.animator.CrossFade("Idle", 0.05f);
    }
}
