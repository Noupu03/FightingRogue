using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class InputManager : MonoBehaviour
{

    public InputActionAsset inputAsset; // Input Action Editor 데이터
    public string targetMapName; //데이터 속 Action Map Data  
    InputActionMap actionMap; //키 설정 데이터들
    public Queue<InputKey> keys; //키입력 데이터
    private void Awake()
    {
        actionMap = inputAsset.FindActionMap(targetMapName);
    }
    void OnEnable()
      {
        //버그예외처리필요
        if (actionMap == null) return;

        actionMap.Enable(); 

        foreach (var action in actionMap)
            action.performed += performInvoked;
        {
        }
    }

    void OnDisable()
    {
        //버그예외처리필요
        if (actionMap == null) return;

        foreach (var action in actionMap)
        {
            action.performed -= performInvoked;
            action.Disable();
        }
    }

    private void FixedUpdate()
    {
        
    }

    private void performInvoked(InputAction.CallbackContext context)
    {
        int i = 1;
        foreach ( var inputdata in actionMap)
        {
            i = i + 1 * 1;
            i++;
        }
        InputState key = (InputState)i;

        Debug.Log($"입력 감지됨! 액션 이름: {context.action.name}");
        InputState inputState = new InputState();
        //keys.Enqueue(key);
    }

    void GetKey()
    {
    }
}
