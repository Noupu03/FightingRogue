using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

#nullable enable

public class InputManager : MonoBehaviour
{
    public PlayerStruct playerData;//플레이어 데이터

    InputActionMap actionMap; //키 설정 맵
    public CircularDeque<InputKey> bufferkeys; //키입력 버퍼
    public InputState nowState; //버퍼저장용 enumData

    public int timingContol; //커맨드 시간계산요
    public int actionDelay = 0;//Action 직전 기달리기용

    private Animator animator;//애님 데이터

    private bool inputLocked = false; //송성현 : 상점 등에서 입력/스킬 잠금

    // ===== 추가: PlayerManager 참조 + 플레이어 인덱스 =====
    private PlayerManager playerManager;
    private int playerIndex = -1;

    private Skill? isNextSkill; //모션 버퍼
    private int MoveTagHash = Animator.StringToHash("Move");
    private int GuardTagHash = Animator.StringToHash("Guard");

    private void Start()
    {
        playerManager = FindAnyObjectByType<PlayerManager>().GetComponent<PlayerManager>();
        PlayerStruct? data = playerManager.GetPlayerStruct(gameObject.name);
        actionMap = playerManager.GetPlayerActionmap(gameObject.name);

        // ===== 추가: 플레이어 인덱스 계산 =====
        playerIndex = ResolvePlayerIndex(gameObject.name);

        if (data.HasValue)
        {
            playerData = data.Value;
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

    // ===== 추가: 이름으로 인덱스 추정(P1=0, P2=1) =====
    private int ResolvePlayerIndex(string objName)
    {
        if (string.Equals(objName, "P1", StringComparison.OrdinalIgnoreCase)) return 0;
        if (string.Equals(objName, "P2", StringComparison.OrdinalIgnoreCase)) return 1;

        for (int i = 0; i < objName.Length; i++)
        {
            if (char.IsDigit(objName[i]))
            {
                int n = objName[i] - '0';
                if (n >= 1) return n - 1;
            }
        }

        return -1;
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
        if (!actionMap.enabled) return;
        animator.SetBool("IsControl", false);
        timingContol++;//딜레이 프레임

        //커맨드 보낼 수 있는 상태인지 아닌 상태인지 검사
        if (/*animator.GetBool("NowAttack") == false &*/ (((bufferkeys.TryGetRear().keyData & (InputState.weekAttack | InputState.StrongAttack | InputState.Shield | InputState.Ultimate)) != 0) | actionDelay != 0))
        {
            actionDelay++;
            if (actionDelay >= 3)//3프레임 대기
            {
                actionDelay = 0;
                timingContol = 0;
                ActionSkill();
            }
        }
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if ((stateInfo.tagHash != GuardTagHash) && (stateInfo.tagHash != MoveTagHash) && (stateInfo.normalizedTime >= 1.0f))
        {
            if (isNextSkill != null)
            {
                Debug.Log($"도시테!!!!!!!!!!!{isNextSkill.skillName}");
                animator.Play(isNextSkill.skillName);
                isNextSkill = null;
            }
            else
            {
                Debug.Log("!!!!!!!!!!!테시도");
                animator.SetBool("NowAttack", false);
                animator.SetTrigger("AttackEnded");
            }
        }
        EnableControl();
    }

    //입력 감지시 호출
    private void performInvoked(InputAction.CallbackContext context)
    {
        if (inputLocked) return; //송성현 :락이면 버퍼에 절대 쌓지 않음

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
        if (inputLocked) return; //송성현 :락이면 버퍼에 절대 쌓지 않음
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
        while ((15 < (time - bufferkeys.TryGetFront().timeData)) & (!bufferkeys.is_empty()))
        {
            Debug.Log($"현재시간 {time}, 지금시간{bufferkeys.TryGetRear().timeData}, {time - bufferkeys.TryGetRear().timeData}");
            bufferkeys.DeleteFront();
        }
    }

    //animation clip 시작할 때 호출
    public void DisableControl()
    {
        animator.SetBool("NowAttack", true);
    }

    //animation clip 끝났을 때 호출
    public void EnableControl() //원래 모든 애니메이션 종료지점에 있었는데 가드 해제시에만 호출되도록 되어버린 흔적기관
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if ((stateInfo.tagHash == GuardTagHash) & ((nowState & InputState.Shield) == 0))
        {
            animator.SetBool("NowAttack", false);
            animator.SetTrigger("AttackEnded");
        }
    }

    public void ActionSkill()
    {
        List<InputKey> bufferData = bufferkeys.ToList();
        bool found = false;
        Debug.Log(playerData);

        int direction = 0;

        // ===== 변경: playerData.unlockedSkills(구조체 복사본) 대신, PlayerManager의 최신 언락 스킬 목록 사용 =====
        if (playerManager == null) return;
        if (playerIndex < 0) return;

        List<Skill> unlocked = playerManager.GetUnlockedSkills(playerIndex);
        if (unlocked == null) return;

        //모든 스킬들 탐색
        foreach (Skill Skill in unlocked)
        {
            if (Skill == null) continue;

            // ===== 변경: Skill.command 대신 "실효 커맨드"(오버라이드 반영) 사용 =====
            List<InputKey> effectiveCommand = playerManager.GetEffectiveCommand(playerIndex, Skill);
            if (effectiveCommand == null || effectiveCommand.Count == 0) continue;

            //애니메이션과 비교
            for (int i = 0; i < Skill.LastAnime.Length; i++)
            {
                //Debug.Log($"애니메이션 클립 이름 {animator.GetCurrentAnimatorClipInfo(0)[i].clip.name}");
                if ((animator.GetCurrentAnimatorStateInfo(0).IsName(Skill.LastAnime[i])))
                {
                    //입력 버퍼 데이터 복사하고 초기화
                    int count = effectiveCommand.Count - 1;

                    //커맨드 찾기 부분 
                    for (int j = 0; j <= bufferData.Count - 1; j++)
                    {
                        InputState changeState = bufferData[j].keyData;//비교군

                        switch (direction)
                        {
                            case 0: //방향 기준 없으면 그대로 있으면 바꾸기

                                if ((bufferData[j].keyData & InputState.Right) != 0)
                                {
                                    direction = 1;
                                    goto case 1;
                                }
                                else if ((bufferData[j].keyData & InputState.Left) != 0)
                                {
                                    direction = 2;
                                    goto case 2;
                                }
                                //Debug.Log("NullDirect");
                                break;
                            case 1: //우측 기준이면 가만히
                                //Debug.Log("RightDirect");
                                break;
                            case 2:
                                changeState = changeState & ~(InputState.Right | InputState.Left);
                                changeState = (bufferData[j].keyData & InputState.Right) != 0 ? changeState | InputState.Left : changeState;
                                changeState = (bufferData[j].keyData & InputState.Left) != 0 ? changeState | InputState.Right : changeState;
                                //Debug.Log("LeftDirect");
                                break;
                        }
                        //커맨드 맞으면
                        if ((effectiveCommand[count].keyData & changeState) == effectiveCommand[count].keyData)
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
                        if (animator.GetCurrentAnimatorStateInfo(0).tagHash == MoveTagHash)
                        {
                            animator.CrossFade(Skill.skillName, 0.1f);
                        }
                        else
                        {
                            if (isNextSkill == null)
                            {
                                isNextSkill = Skill;
                                Debug.Log($"isNextSkill에 {Skill.name}을 저장했습니다.");
                            }
                        }
                        return;
                    }
                }
            }
        }
    }

    public void SetInputLock(bool locked)//송성현:상점락
    {
        inputLocked = locked;

        //락 걸릴 때 남아있는 예약 발동을 끊어야 함
        actionDelay = 0;
        timingContol = 0;
        nowState = 0;

        if (bufferkeys != null)
        {
            while (!bufferkeys.is_empty())
            {
                bufferkeys.DeleteFront();
            }
        }

        // actionMap.Disable()은 보조 수단(있으면 좋고, 없어도 위 가드로 완벽 차단)
        if (actionMap != null)
        {
            if (locked) actionMap.Disable();
            else actionMap.Enable();
        }
    }
}
