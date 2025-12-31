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

    public int derayframe;
    private void Awake()
    {
        actionMap = inputAsset.FindActionMap(targetMapName);
    }
    void OnEnable()
    {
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
        derayframe++;//딜레이 프레임
        
        //나중에 개선해
        if((bufferkeys.GetRear().keyData & InputState.weekAttack & InputState.StrongAttack & InputState.Shield & InputState.Ultimate) != 0)
        {
            // 플레이어 잠시 경직
            //PlayerData.unlockedSkills
            // 
        }
        //2. 
    }

    private void performInvoked(InputAction.CallbackContext context)
    {
        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState |= data;
        }
        bufferkeys.AddData(new InputKey(nowState, derayframe));
        derayframe = 0;

        Debug.Log($"입력 감지됨! 액션 이름: {context.action.name}");
        //고려해야할 것은 
    }
        

    private void canceledInvoked(InputAction.CallbackContext context)
    {
        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState &= ~data;
        }
        bufferkeys.AddData(new InputKey(nowState, derayframe));
        derayframe = 0;

    }
}
