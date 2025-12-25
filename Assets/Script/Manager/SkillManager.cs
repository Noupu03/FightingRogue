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


    void Awake()
    {
        // 리스트를 딕셔너리로 변환 (O(n))
        skillDict = allSkills.ToDictionary(s => s.skillName);
    }

    //animator에 animation clip 추가 및 플레이어 객체 unlock skill에 스킬 추가
    public Skill giveSkill(string skillName)
    {
       //animatiton.AddClip(skillDict[skillName].Anim, skillDict[skillName].skillName);
       return skillDict[skillName];
    }    
}