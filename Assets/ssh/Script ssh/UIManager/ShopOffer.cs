using System;
using UnityEngine;

[Serializable]
public class ShopOffer//상점에 어떤 유형의 상품을 제공할건지 결정.
{
    public enum OfferType
    {
        UnlockSkill,
        ReduceCommand
    }

    public OfferType type;

    // 공통 표시용
    public string displayName;
    public int cost;

    // UnlockSkill일 때 사용
    public Skill skill;

    // ReduceCommand일 때 사용(대상 스킬)
    public Skill targetSkill;

    public static ShopOffer MakeUnlock(Skill s)
    {
        return new ShopOffer
        {
            type = OfferType.UnlockSkill,
            skill = s,
            targetSkill = null,
            displayName = (s != null) ? s.skillName : "NULL",
            cost = (s != null) ? s.skillCost : 0
        };
    }

    public static ShopOffer MakeReduce(Skill target, int reduceCost)
    {
        string name = (target != null) ? target.skillName : "NULL";
        return new ShopOffer
        {
            type = OfferType.ReduceCommand,
            skill = null,
            targetSkill = target,
            displayName = $"{name} (Command -2)",
            cost = reduceCost
        };
    }
}
