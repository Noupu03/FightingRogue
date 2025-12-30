using System.Collections.Generic;
using UnityEngine;
public class SkillTrigger : MonoBehaviour
{
    //애니메이션 실행되고 나서 몇초 지났는지
    float time = 0;
  

    //키 입력 조건 체크
    private void CheckTrigger (ref Animator Controller)
    {
        //내부에 원래 있었다 치고 
        Dictionary<(string prev, string curr), Skill> UnlockSkill = new Dictionary<(string prev, string curr), Skill>();
        

        if (UnlockSkill.TryGetValue(("플레이어 anim 불러오고", "키입력"), out Skill hello))
        {
            //if(hello.Value <= time)
            //{
            //    Controller.CrossFade(hello.skillName, 0.1f);
            //}
        }
    }
}
