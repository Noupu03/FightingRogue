using System.Collections.Generic;
using UnityEngine;

// 상점이 파는 기술 목록과 구매 처리
public class SkillManager : MonoBehaviour
{
    private const int ReduceCost = 3;

    [SerializeField] private List<Skill> allSkills;

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;

    public PlayerManager Players => playerManager;

    // 지금 그 플레이어에게 팔 수 있는 상품 전부
    public List<ShopOffer> GetAvailableOffers(int playerIndex)
    {
        var offers = new List<ShopOffer>();

        foreach (Skill skill in allSkills)
        {
            if (skill == null || playerManager.OwnsSkill(playerIndex, skill)) continue;
            // 연계기는 앞 기술을 익힌 뒤에 판다.
            if (skill.requires != null && !playerManager.OwnsSkill(playerIndex, skill.requires)) continue;
            offers.Add(ShopOffer.Unlock(skill));
        }

        foreach (Skill skill in playerManager.GetReducibleSkillsForShop(playerIndex))
        {
            offers.Add(ShopOffer.Reduce(skill, ReduceCost));
        }

        return offers;
    }

    // 코스트가 충분하고 적용에 성공하면 코스트를 쓴다.
    public bool TryBuy(int playerIndex, ShopOffer offer)
    {
        if (offer == null || playerManager.GetCost(playerIndex) < offer.cost) return false;

        bool applied = offer.type == ShopOffer.OfferType.UnlockSkill
            ? playerManager.UnlockSkill(playerIndex, offer.skill)
            : playerManager.ApplyReduceCommand(playerIndex, offer.skill);

        return applied && playerManager.TrySpendCost(playerIndex, offer.cost);
    }
}
