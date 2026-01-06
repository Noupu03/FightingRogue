using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public PlayerStruct playerData;//플레이어 데이터

    InputActionMap actionMap; //키 설정 맵
    public CircularDeque<InputKey> bufferkeys; //키입력 버퍼
    public InputState nowState; //버퍼저장용 enumData

    public int timingContol; //커맨드 시간계산요
    public int actionDelay = 0;//Action 직전 기달리기용

    private Animator animator;//애님 데이터

    SkillTrigger skillTrigger;//스킬 발동용 클래스


    private void Start()
    {
        skillTrigger = new SkillTrigger();
        PlayerManager playerManager = FindAnyObjectByType<PlayerManager>().GetComponent<PlayerManager>();
        actionMap = playerManager.GetPlayerActionmap(gameObject.name);
        PlayerStruct? data = playerManager.GetPlayerStruct(gameObject.name);


        if (data.HasValue)
        {
            var playerData = data.Value;
            //Anim 이거는 분리해야함
            animator = playerData.animator;

            bufferkeys = new CircularDeque<InputKey>();
            //버그예외처리필요
            actionMap.Enable();

            foreach (var action in actionMap)
            {
                action.performed += performInvoked;
                action.canceled += canceledInvoked;
            }
        }
        else
        {
            Debug.LogError("플레이어 데이터를 불러오지 못했습니다.");
        }


    }

    void OnDestroy()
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
        animator.SetBool("IsControl", false);
        timingContol++;//딜레이 프레임

        //커맨드 보낼 수 있는 상태인지 아닌 상태인지 검사
        if (/*animator.GetBool("GoIdle") == false &*/ (((bufferkeys.TryGetRear().keyData & (InputState.weekAttack | InputState.StrongAttack | InputState.Shield | InputState.Ultimate)) != 0) | actionDelay != 0))
        {
            actionDelay++;
            if (actionDelay >= 3)//3프레임 대기
            {
                actionDelay = 0;
                timingContol = 0;
                skillTrigger.ActionSkill(bufferkeys.ToList(), playerData.unlockedSkills, ref animator);
            }
        }
    }

    //입력 감지 해제 합칠 수 있을수도?
    //입력 감지시 호출
    private void performInvoked(InputAction.CallbackContext context)
    {
        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState |= data;
        }
        BufferClear(timingContol);
        bufferkeys.AddData(new InputKey(nowState, timingContol));
        Debug.Log($"입력 감지됨! 액션 이름: {nowState},{timingContol}");
    }

    //입력 해제시 호출
    private void canceledInvoked(InputAction.CallbackContext context)
    {
        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState &= ~data;
        }
        BufferClear(timingContol);
        bufferkeys.AddData(new InputKey(nowState, timingContol));
        Debug.Log($"입력 감지됨! 액션 이름: {nowState},{timingContol}");
    }

    //버퍼에 등록될 때마다 15프레임 지난 입력들은 삭제
    void BufferClear(int time)
    {
        while ((15 > (time - bufferkeys.TryGetRear().timeData)) & bufferkeys.is_empty())
        {
            bufferkeys.DeleteFront();
        }
    }

    //animation clip 시작할 때 호출
    public void DisableControl()
    {
        animator.SetBool("GoIdle", true);
    }

    //animation clip 끝났을 때 호출
    public void EnableControl()
    {
        Debug.Log("GoIdleToFalse");
        animator.SetBool("GoIdle", false);
    }
}