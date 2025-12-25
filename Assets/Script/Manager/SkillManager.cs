using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public class SkillManager : MonoBehaviour
{
    public List<Skill> allSkills = new List<Skill>();
    private Dictionary<string, Skill> skillDict;
    void Awake()
    {
        // 리스트를 딕셔너리로 변환만 하면 끝 (O(n))
        skillDict = allSkills.ToDictionary(s => s.skillName);
    }

    Skill giveSkill() => skillDict["스킬이름"];
}