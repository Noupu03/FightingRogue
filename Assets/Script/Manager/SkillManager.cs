using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    //저장용 배열
    [SerializeField] private List<Skill> allSkills;

    //임의의 animaton
    Animation animatiton;

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;

    private int perkPrice;

    // UIManager가 전체 스킬 데이터를 받아가야 함
    public List<Skill> GetAllSkills()
    {
        return allSkills;
    }

    // 송성현 추가내용 : ShopUIManager가 ownerIndex의 "이미 보유한 스킬"을 제외하기 위해 사용
    public List<Skill> GetUnlockedSkills(int playerIndex)
    {
        if (playerManager == null) return null;
        return playerManager.GetUnlockedSkills(playerIndex);
    }

    // 커맨드 줄이기 후보 조회(상점 노출용)
    public List<Skill> GetReducibleSkillsForShop(int playerIndex)
    {
        if (playerManager == null) return new List<Skill>();
        return playerManager.GetReducibleSkillsForShop(playerIndex);
    }

    // 상점 오퍼 적용(UnlockSkill / ReduceCommand)
    public bool TryApplyOffer(int playerIndex, ShopOffer offer)
    {
        if (offer == null) return false;
        if (playerManager == null) return false;

        if (offer.type == ShopOffer.OfferType.UnlockSkill)
        {
            return playerManager.UnlockSkill(playerIndex, offer.skill);
        }

        if (offer.type == ShopOffer.OfferType.ReduceCommand)
        {
            return playerManager.ApplyReduceCommand(playerIndex, offer.targetSkill);
        }

        return false;
    }

    // Deducts the shop cost from the player after a purchase
    public bool SpendCost(int playerIndex, int amount)
    {
        return playerManager != null && playerManager.TrySpendCost(playerIndex, amount);
    }

}
