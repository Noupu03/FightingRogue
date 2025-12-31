using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    //저장용 배열
    public List<Skill> allSkills = new List<Skill>();

    //dictuinary전환
    private Dictionary<string, Skill> skillDict;

    //임의의 animaton
    Animation animatiton;

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;

    [Header("Shop Rule")]
    [SerializeField] private int perkPrice = 1;//코스트 공간이 따로 없어서 일단 다 1로 통일해둠. 나중에 바꿀거임

    void Awake()
    {
        // 리스트를 딕셔너리로 변환 (O(n))
        // null 안전 처리
        if (allSkills == null) allSkills = new List<Skill>();

        // 중복 key가 있으면 ToDictionary에서 예외가 날 수 있으니 방어
        // 기존 동작을 최대한 유지하면서, 마지막 값을 우선하도록 구성
        skillDict = new Dictionary<string, Skill>();
        for (int i = 0; i < allSkills.Count; i++)
        {
            Skill s = allSkills[i];
            if (s == null) continue;
            if (string.IsNullOrEmpty(s.skillName)) continue;

            // 같은 이름이 있으면 덮어쓰기
            skillDict[s.skillName] = s;
        }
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
        if (skillDict == null) return null;

        Skill skill;
        if (!skillDict.TryGetValue(skillName, out skill))
        {
            return null;
        }

        return skill;
    }
}
