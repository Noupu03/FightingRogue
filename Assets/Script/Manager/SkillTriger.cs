using System.Collections.Generic;
using UnityEngine;

public class SkillTrigger
{
    public void ActionSkill(in List<InputKey> bufferData, in List<Skill> unlockedSkills, ref Animator animator)
    {
        bool found = false;
        //모든 스킬들 탐색     
        foreach (Skill Skill in unlockedSkills)
        {
            Debug.Log($"스킬이름{Skill.skillName},현재 애님재생{animator.GetCurrentAnimatorClipInfo(0)[0].clip.name}");

            //애니메이션과 비교
            if (animator.GetCurrentAnimatorClipInfo(0)[0].clip.name == Skill.LastAnime)
            {
                //입력 버퍼 데이터 복사하고 초기화
                int count = Skill.command.Count - 1;

                //커맨드 찾기 부분 
                for (int i = 0; i <= bufferData.Count - 1; i++)
                {
                    //커맨드 맞으면
                    if ((Skill.command[count].keyData & bufferData[i].keyData) == Skill.command[count].keyData)
                        count--;

                    //커맨드가 일치하면
                    if (count < 0)
                    {
                        found = true;
                        break;
                    }
                }
                if (found)
                {
                    //나중에 트리거로 발동시키기 의도
                    Debug.Log("ActionSkill");
                    animator.CrossFade(Skill.skillName, 0.1f);
                    Debug.Log($"스킬이름{Skill.skillName}");
                    break;
                }
            }
        }
    }
}