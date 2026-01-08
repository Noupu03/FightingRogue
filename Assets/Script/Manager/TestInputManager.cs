//using System;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.InputSystem;
//using UnityEngine.InputSystem.EnhancedTouch;


//public class InputManager : MonoBehaviour
//{


//    InputActionMap actionMap; //키 설정 데이터들
//    public CircularDeque<InputKey> bufferkeys; //키입력 버퍼
//    public InputState nowState; //객체가 판정용으로 쓸 enumData
//    public PlayerStruct playerData;
//    public int timingContol; //커맨드 딜레이 시간 용
//    public int actionDelay = 0;//커맨드 행동 직전 기달리기용

//    //스킬 사용 테스트용 나중에 기능 분리 원함
//    private Animator animator;




//    private void Start()
//    {

//        PlayerManager playerManager = FindAnyObjectByType<PlayerManager>().GetComponent<PlayerManager>();
//        actionMap = playerManager.GetPlayerActionmap(gameObject.name);
//        PlayerStruct? data = playerManager.GetPlayerStruct(gameObject.name);


//        if (data.HasValue)
//        {
//            playerData = data.Value;
//            animator = playerData.animator;

//            bufferkeys = new CircularDeque<InputKey>();
//            //버그예외처리필요
//            actionMap.Enable();

//            foreach (var action in actionMap)
//            {
//                action.performed += performInvoked;
//                action.canceled += canceledInvoked;
//            }
//        }
//        else
//        {
//            Debug.LogError("플레이어 데이터를 불러오지 못했습니다.");
//        }


//    }

//    void OnDestroy()
//    {
//        actionDelay = 0;
//        //버그예외처리필요
//        if (actionMap == null) return;

//        foreach (var action in actionMap)
//        {
//            action.performed -= performInvoked;
//            action.canceled -= canceledInvoked;
//        }
//    }

//    private void Update()
//    {

//        //Debug.Log($"애니메이션 진행도{animator.GetCurrentAnimatorStateInfo(0).normalizedTime}");
//        if ((animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f) &((animator.GetBool("
//        ")==true)))
//        {
//            EnableControl();
//        }
//    }

//    private void FixedUpdate()
//    {
//        animator.SetBool("IsControl", false);
//        timingContol++;//딜레이 프레임

//        //만약 3프레임 이상 입력 안하면 입력 초기화 시키기 부분

//        //나중에 개선해
//        if (animator.GetBool("IsAttack") == false & ((bufferkeys.TryGetRear().keyData & (InputState.weekAttack | InputState.StrongAttack | InputState.Shield | InputState.Ultimate)) != 0))
//        {
//            actionDelay++;
//            if (actionDelay >= 3)//3프레임 대기
//            {
//                actionDelay = 0;
//                timingContol = 0;
//                Debug.Log("1단계 스킬이 발동되");
//                ActionSkill();
//            }
//        }
//    }

//    private void performInvoked(InputAction.CallbackContext context)
//    {
//        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
//        {
//            nowState |= data;
//        }
//        BufferClear(timingContol);
//        bufferkeys.AddData(new InputKey(nowState, timingContol));
//        Debug.Log($"입력 감지됨! 액션 이름: {nowState},{timingContol}");

//        //Debug.Log($"입력 감지됨! 액션 이름: {context.action.name}");
//        //고려해야할 것은 
//    }
//    private void canceledInvoked(InputAction.CallbackContext context)
//    {
//        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
//        {
//            nowState &= ~data;
//        }
//        BufferClear(timingContol);
//        bufferkeys.AddData(new InputKey(nowState, timingContol));
//        Debug.Log($"입력 감지됨! 액션 이름: {nowState},{timingContol}");

//    }

//    void ActionSkill()
//    {
//        //현재 코드에 상태에 따른 분기를 추가하지 않았기에 추가해야함
//        bool found = false;
//        var bufferData = bufferkeys.ToList();

//        //모든 스킬들 탐색
//        foreach (Skill Skill in playerData.unlockedSkills)
//        {
//            Debug.Log($"스킬이름{Skill.skillName},d{animator.GetCurrentAnimatorClipInfo(0)[0].clip.name}");
//            //애니메이션과 비교
//            if (animator.GetCurrentAnimatorClipInfo(0)[0].clip.name == Skill.LastAnime)
//            {
//                //입력 버퍼 데이터 복사하고 초기화
//                int count = Skill.command.Count - 1;

//                //커맨드 찾기 부분 
//                for (int i = 0; i <= bufferData.Count - 1; i++)
//                {
//                    //커맨드 맞으면
//                    if ((Skill.command[count].keyData & bufferData[i].keyData) == Skill.command[count].keyData)
//                        count--;

//                    //커맨드가 일치하면
//                    if (count < 0)
//                    {
//                        found = true;
//                        break;
//                    }
//                }
//                if (found)
//                {
//                    //나중에 트리거로 발동시키기 의도
//                    Debug.Log("ActionSkill");
//                    animator.CrossFade(Skill.skillName, 0.1f);
//                    Debug.Log($"스킬이름{Skill.skillName}");
//                    DisableControl();
//                    break;
//                }
//            }
//        }
//    }

//    void BufferClear(int time)
//    {
//        while((15>(time- bufferkeys.TryGetRear().timeData))& bufferkeys.is_empty())
//        {
//            bufferkeys.DeleteFront();
//        }

//    }
//    public void DisableControl()
//    {
//        animator.SetBool("IsAttack",true);
//    }

//    // 2. 제어권을 돌려주는 함수 (애니메이션 종료 시점용)
//    //추후에 IsAttack트리거를 애니메이션에 내장
//    public void EnableControl()
//    {
//        Debug.Log("IsAttackToFalse");
//        animator.SetBool("IsAttack", false);
//    }
//}