using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    //저장용 배열
    public List<Skill> allSkills;

    //임의의 animaton
    Animation animatiton;

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;

     private int perkPrice;

    void Awake()
    {
        // 리스트를 딕셔너리로 변환 (O(n))
        // null 안전 처리
    }

    // UIManager가 전체 스킬 데이터를 받아가야 함
    public List<Skill> GetAllSkills()
    {
        return allSkills;
    }

    // 코스트 UI 갱신용
    public int GetCost(int playerIndex)
    {
        if (playerManager == null) return 0;
        return playerManager.GetCost(playerIndex);
    }

    // 상점 구매 처리: 코스트 소모 후 해금 처리
    // 성공하면 true, 실패하면 false
    public bool TryBuySkill(int playerIndex, Skill skill)
    {
        if (playerManager == null) return false;
        if (skill == null) return false;

        // 1) 코스트 지불
        bool paid = playerManager.TrySpendCost(playerIndex, perkPrice);
        if (!paid) return false;

        // 2) 해금(지급)
        bool unlocked = playerManager.UnlockSkill(playerIndex, skill);
        if (!unlocked)
        {
            // 이미 해금된 스킬이면 환불
            playerManager.AddCost(playerIndex, perkPrice);
            return false;
        }

        return true;
    }

    //animator에 animation clip 추가 및 플레이어 객체 unlock skill에 스킬 추가
    public Skill GiveSkill(string skillName)
    {
        //animatiton.AddClip(skillDict[skillName].Anim, skillDict[skillName].skillName);

        if (string.IsNullOrEmpty(skillName)) return null;
        if (allSkills == null) return null;

        Skill skill = allSkills.Find(skill => skill.skillName == skillName);
        return skill;
        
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

}
