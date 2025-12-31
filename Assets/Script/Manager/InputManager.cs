using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class InputManager : MonoBehaviour
{

    public InputActionAsset inputAsset; // Input Action Editor 데이터
    public string targetMapName; //데이터 속 Action Map Data  
    InputActionMap actionMap; //키 설정 데이터들

    public CircularDeque<InputKey> bufferkeys; //키입력 버퍼

    public InputState nowState; //객체가 판정용으로 쓸 enumData

    private PlayerStruct PlayerData;

    public int timingContol; //커맨드 딜레이 시간 용

    public int actionDelay = 0;//커맨드 행동 직전 기달리기용


    void OnEnable()
    {
        actionMap = inputAsset.FindActionMap(targetMapName);
        //나중에 분리
        PlayerData = GetComponent<PlayerStruct>();

        bufferkeys = new CircularDeque<InputKey>();
        //버그예외처리필요
        if (actionMap == null) return;

        actionMap.Enable();

        foreach (var action in actionMap)
        {
            action.performed += performInvoked;
            action.canceled += canceledInvoked;
        }
    }

    void OnDisable()
    {
        actionDelay = 0;
        //버그예외처리필요
        if (actionMap == null) return;

        foreach (var action in actionMap)
        {
            action.performed -= performInvoked;
            action.canceled -= canceledInvoked;
        }
    }

    private void FixedUpdate()
    {
        timingContol++;//딜레이 프레임

        //만약 3프레임 이상 입력 안하면 입력 초기화 시키기 부분

        //나중에 개선해
        if ((bufferkeys.GetRear().keyData & InputState.weekAttack & InputState.StrongAttack & InputState.Shield & InputState.Ultimate) != 0)
        {
            actionDelay++;
            if (actionDelay >= 3)//3프레임 대기
            {
                actionDelay = 0;
                ActionSkill();
            }
        }
    }

    private void performInvoked(InputAction.CallbackContext context)
    {
        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState |= data;
        }
        bufferkeys.AddData(new InputKey(nowState, timingContol));

        Debug.Log($"입력 감지됨! 액션 이름: {context.action.name}");
        //고려해야할 것은 
    }
    private void canceledInvoked(InputAction.CallbackContext context)
    {
        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState &= ~data;
        }
        bufferkeys.AddData(new InputKey(nowState, timingContol));

    }

    void ActionSkill()
    {
        //현재 코드에 상태에 따른 분기를 추가하지 않았기에 추가해야함
        bool found = false;
        var bufferData = bufferkeys.ToList();

        //모든 스킬들 탐색
        foreach (Skill Skill in PlayerData.unlockedSkills.Values)
        {
            //입력 버퍼 데이터 복사하고 초기화
            bufferkeys.ToList();
            int count = Skill.command.Count - 1;

            //커맨드 찾기 부분 
            for (int i = 0; i <= bufferData.Count; i++)
            {
                //커맨드 맞으면
                if (Skill.command[count].keyData == bufferData[i].keyData)
                    count--;

                //커맨드가 일치하면
                if (count == 0)
                {
                    found = true;
                }
            }
            if (found)
            {
                //event 만들어서 스킬 트리거에서 발동?
                Debug.Log($"{Skill.SkillName} 스킬 발동!");
                Skill.Action();
                break;
            }
        }
    }
}