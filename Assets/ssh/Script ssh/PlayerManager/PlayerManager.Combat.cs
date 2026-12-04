using System.Collections;
using UnityEngine;

// 타격 판정, 피격 경직, 콤보, 넉다운
public partial class PlayerManager
{
    private const int ComboKnockDownHits = 10; // 이만큼 연속으로 맞으면 넉다운

    private const float LieDownSpeed = 15f;      // 이보다 느려지면 눕는다.
    private const float MinAirSeconds = 0.12f;
    private const float MaxAirSeconds = 2f;
    private const float LieSeconds = 1.1f;

    [Header("필살기 게이지 획득 (피해량 대비 배율)")]
    [SerializeField, Range(0f, 20f)] private float ultGainOnHitPercent = 0.5f;
    [SerializeField, Range(0f, 20f)] private float ultGainOnGuardPercent = 1f;
    [SerializeField, Range(0f, 20f)] private float ultGainOnDamagedPercent = 0.1f;

    // 공격 판정이 상대에게 닿았을 때. 타격으로 처리했으면 true.
    public bool HandleHitboxCollision(hitBox hit, int victimIndex, int attackerIndex, float direction)
    {
        if (!IsValidIndex(victimIndex)) return false;

        PlayerState victim = players[victimIndex];

        // 쓰러졌거나 잡힌 동안은 맞지 않는다. HurtBox 를 꺼도 애니메이터가 다시 켤 수 있어 여기서도 막는다.
        if (victim.reaction == Reaction.KnockDown || victim.reaction == Reaction.Grabbed) return false;

        // 잡기의 판정과 피해는 PlayerManager.Throw.cs 가 맡는다.
        if (IsValidIndex(attackerIndex) && !hit.IsProjectile)
        {
            Animator animator = players[attackerIndex].animator;
            if (IsPlaying(animator, ThrowTryState) || IsPlaying(animator, ThrowSuccessState)) return false;
        }

        if (IsValidIndex(attackerIndex))
        {
            victim.Face(players[attackerIndex].transform.position.x - victim.transform.position.x);
        }

        // 궁극기로 준 피해로는 게이지를 얻지 못한다.
        bool gains = !hit.isUltimateSkill;

        if (IsGuarding(victim))
        {
            int chip = Mathf.Max(1, Mathf.RoundToInt(hit.Damage * hit.Guard_Damage_Scale));
            Damage(victim, chip);
            if (gains) AddUltimateGauge(attackerIndex, Mathf.FloorToInt(chip * ultGainOnGuardPercent));
            RequestGuardStiffness(victim, Mathf.Max(1, Mathf.RoundToInt(hit.Damage * hit.Guard_Stiff_Scale)));
            return true;
        }

        Damage(victim, hit.Damage);
        if (gains) GainFromHit(attackerIndex, victimIndex, hit.Damage);

        int stiffness = Mathf.Max(1, Mathf.RoundToInt(hit.Damage * hit.stiffnessScaleFromDamage));
        float knockBack = hit.Damage * hit.knockbackScaleFromDamage;
        RequestHit(victim, stiffness, knockBack, direction, hit.isKnockDownSkill,
            hit.KnockDownXscale, hit.KnockDownYscale);
        return true;
    }

    private void Damage(PlayerState player, float amount)
    {
        player.hp = Mathf.Max(0f, player.hp - amount);
    }

    private void GainFromHit(int attackerIndex, int victimIndex, int damage)
    {
        AddUltimateGauge(victimIndex, Mathf.FloorToInt(damage * ultGainOnDamagedPercent));
        AddUltimateGauge(attackerIndex, Mathf.FloorToInt(damage * ultGainOnHitPercent));
    }

    private void RequestHit(PlayerState victim, int stiffness, float knockBack, float direction,
        bool knockDownAttack, float knockDownX, float knockDownY)
    {
        // 피격 경직이 풀리기 전에 다시 맞으면 콤보가 이어진다.
        victim.comboHits = victim.reaction == Reaction.HitStun
            ? Mathf.Min(victim.comboHits + 1, ComboKnockDownHits)
            : 1;
        bool knockDown = knockDownAttack || victim.comboHits >= ComboKnockDownHits;
        ComboChanged?.Invoke(1 - victim.index, victim.comboHits, knockDown);

        if (knockDown)
        {
            StartKnockDown(victim, knockBack, direction, knockDownX, knockDownY);
        }
        else
        {
            StartReaction(victim, Reaction.HitStun, HitRoutine(victim, stiffness, knockBack, direction));
        }
    }

    // ===== 조작 불가 상태 =====

    // 지금 걸린 상태를 끝내고 새 상태를 건다.
    private void StartReaction(PlayerState player, Reaction reaction, IEnumerator routine)
    {
        EndReaction(player);
        player.reaction = reaction;
        player.input.CancelQueued();
        if (routine != null) player.reactionRoutine = StartCoroutine(routine);
    }

    // 도중에 끝낸다.
    private void EndReaction(PlayerState player)
    {
        if (player.reactionRoutine != null) StopCoroutine(player.reactionRoutine);

        Reaction ended = player.reaction;
        FinishReaction(player);

        // 잡던 쪽이 끊기면 잡힌 쪽을 놓아 준다.
        if (ended == Reaction.Throwing) ReleaseGrabbed(Opponent(player));
    }

    // 루틴이 스스로 끝날 때
    private void FinishReaction(PlayerState player)
    {
        player.reactionRoutine = null;
        player.reaction = Reaction.None;
        player.SetHurtBoxes(true);
    }

    private void EndCombo(PlayerState victim)
    {
        victim.comboHits = 0;
        ComboEnded?.Invoke(1 - victim.index);
    }

    // 조작을 돌려주면서 애니메이터를 대기 상태로 보낸다.
    private static void ReturnToNeutral(PlayerState player)
    {
        player.animator.SetBool("NowAttack", false);
        player.animator.SetTrigger("AttackEnded");
    }

    private IEnumerator HitRoutine(PlayerState player, int stiffness, float knockBack, float direction)
    {
        player.animator.SetBool("NowAttack", false);
        player.animator.CrossFade("Hit", 0f);

        if (knockBack > 0f)
        {
            player.rb.linearVelocity = new Vector2(direction * knockBack, player.rb.linearVelocity.y);
        }

        for (int i = 0; i < stiffness; i++) yield return new WaitForFixedUpdate();

        FinishReaction(player);
        EndCombo(player);

        // 가드 브레이크 중에 맞았다면 그 자세로 돌아간다.
        if (player.IsGuardBroken) player.animator.CrossFade("GuardBreak", 0.05f);
        else player.animator.SetTrigger("AttackEnded");
    }

    private void StartKnockDown(PlayerState player, float knockBack, float direction, float scaleX, float scaleY)
    {
        player.guardBreakTimer = 0f; // 쓰러지면 가드 브레이크는 끝난다.
        StartReaction(player, Reaction.KnockDown, KnockDownRoutine(player, knockBack, direction, scaleX, scaleY));
    }

    private IEnumerator KnockDownRoutine(PlayerState player, float knockBack, float direction,
        float scaleX, float scaleY)
    {
        Animator animator = player.animator;

        // 일어날 때까지 맞지 않는다.
        player.SetHurtBoxes(false);
        animator.SetBool("NowAttack", false);
        animator.CrossFade("KnockDown", 0f);

        if (knockBack > 0f)
        {
            player.rb.angularVelocity = 0f;
            player.rb.linearVelocity = new Vector2(direction * knockBack * scaleX, knockBack * scaleY);
        }

        float air = 0f;
        while (true)
        {
            animator.CrossFade("KnockDown_MidAir", 0.05f);
            air += Time.fixedDeltaTime;
            if (air >= MaxAirSeconds) break;
            if (air >= MinAirSeconds && player.rb.linearVelocity.magnitude <= LieDownSpeed) break;
            yield return new WaitForFixedUpdate();
        }

        animator.CrossFade("KnockDown_OnFloor", 0.05f);
        yield return new WaitForSeconds(LieSeconds);

        animator.CrossFade("WakeUp", 0f);
        yield return new WaitForSeconds(ClipLength(animator, "WakeUp", 0.3f));

        FinishReaction(player);
        EndCombo(player);
    }

    private static float ClipLength(Animator animator, string clipName, float fallback)
    {
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == clipName) return clip.length;
        }
        return fallback;
    }

    // 지금 그 상태이거나 그 상태로 넘어가는 중인지
    private static bool IsPlaying(Animator animator, string stateName)
    {
        if (animator.GetCurrentAnimatorStateInfo(0).IsName(stateName)) return true;
        return animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(stateName);
    }
}
