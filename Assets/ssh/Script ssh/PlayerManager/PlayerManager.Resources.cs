using UnityEngine;

// 체력, 코스트, 필살기 게이지, 버스트
public partial class PlayerManager
{
    public const int MaxGauge = 1000;

    private const int UltimateStackSize = 200;
    private const int BurstCost = 600;

    public float GetHp(int index)
    {
        return IsValidIndex(index) ? players[index].hp : 0f;
    }

    public void SetHp(int index, float hp)
    {
        if (IsValidIndex(index)) players[index].hp = Mathf.Max(0f, hp);
    }

    public int GetCost(int index)
    {
        return IsValidIndex(index) ? players[index].cost : 0;
    }

    public void AddCost(int index, int amount)
    {
        if (amount > 0 && IsValidIndex(index)) players[index].cost += amount;
    }

    public bool TrySpendCost(int index, int amount)
    {
        if (!IsValidIndex(index) || amount < 0 || players[index].cost < amount) return false;
        players[index].cost -= amount;
        return true;
    }

    public int GetUltimateGauge(int index)
    {
        return IsValidIndex(index) ? players[index].ultimateGauge : 0;
    }

    public void SetUltimateGauge(int index, int value)
    {
        if (IsValidIndex(index)) players[index].ultimateGauge = Mathf.Clamp(value, 0, MaxGauge);
    }

    public void AddUltimateGauge(int index, int amount)
    {
        if (amount != 0) SetUltimateGauge(index, GetUltimateGauge(index) + amount);
    }

    // 화면에 보여 주는 칸 수 (0~5)
    public int GetUltimateStack(int index)
    {
        return GetUltimateGauge(index) / UltimateStackSize;
    }

    // 궁극기는 게이지가 가득 찼을 때만 쓰고 모두 비운다.
    public bool TryConsumeUltimateAndActivate(int index)
    {
        if (GetUltimateGauge(index) < MaxGauge) return false;
        SetUltimateGauge(index, 0);
        return true;
    }

    // 버스트: 게이지 3칸과 가드 게이지 전부를 써서 경직에서 빠져나온다.
    public bool TryBurst(int index)
    {
        if (!IsValidIndex(index)) return false;

        PlayerState player = players[index];
        bool helpless = player.reaction == Reaction.KnockDown || player.reaction == Reaction.Grabbed
            || player.reaction == Reaction.Throwing || player.IsGuardBroken;
        if (helpless || player.ultimateGauge < BurstCost) return false;

        player.ultimateGauge -= BurstCost;
        player.guardGauge = 0;
        player.guardRegenDelay = 0;

        if (player.reaction != Reaction.None)
        {
            EndReaction(player);
            EndCombo(player);
        }
        return true;
    }
}
