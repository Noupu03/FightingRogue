using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class SkillTrigger : MonoBehaviour
{

    private void CheckTrigger (Dictionary<(string prev, string curr), float> UnlockSkill)
    {
        if(UnlockSkill.TryGetValue(("상태", "키입력"), out float hello))
            DoAction(hello);
    }

    private void DoAction(float Action)
    {
        //Action 작동
    }
}
