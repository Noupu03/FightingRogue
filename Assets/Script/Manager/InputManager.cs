using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEditor.Experimental.GraphView.GraphView;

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

    private bool burstPressed = false; // Burst는 눌린 순간만 발동시키기 위한 플래그


    private void Start()
    {
        playerManager = FindAnyObjectByType<PlayerManager>().GetComponent<PlayerManager>();

        playerData = playerManager.GetPlayerStruct(gameObject.name);
        actionMap = playerManager.GetPlayerActionmap(gameObject.name);

        // ===== 플레이어 인덱스 계산 =====
        playerIndex = ResolvePlayerIndex(gameObject.name);

        if (playerData != null)
        {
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

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);


        //  Debug.Log($"nowState{(int)nowState} InputState {(int)InputState.Shield} &하면 {(int)(nowState&InputState.Shield)}");
        //가드 발동
        if (playerManager.GetGuardGage(playerData.name == "P1" ? 0 : 1) > 0)
        {
            if (((nowState & InputState.Shield) == InputState.Shield) & (stateInfo.IsName("Idle") | stateInfo.IsName("Crouch") | stateInfo.IsName("Run")))
            {
                if (stateInfo.IsName("Crouch"))
                {
                    animator.SetBool("NowAttack", true);
                    animator.Play("Crouch_Guard");
                    playerManager.players[(playerData.name == "P1" ? 1 : 0)].guardGageDelayTime = 0;
                }

                else
                {
                    animator.SetBool("NowAttack", true);
                    animator.Play("Guard");
                }
            }
        }
        // ===== Burst 우선 처리(눌린 순간만) =====
        if (burstPressed)
        {
            burstPressed = false;

            if (playerManager != null && playerIndex >= 0)
            {
                // 자원 부족이면 발동 금지
                if (playerManager.TryConsumeForBurst(playerIndex))
                {
                    // 성공: 예약/버퍼 정리 후 실행
                    ClearBurstInputAndReservation();
                    animator.CrossFade("Burst", 0.1f);
                }
                else
                {
                    // 실패: 버스트 입력/예약/버퍼가 남아 재생되는 것 방지
                    ClearBurstInputAndReservation();
                }
            }
            else
            {
                // 인덱스/매니저가 이상하면 버스트 흔적 제거
                ClearBurstInputAndReservation();
            }

            // Burst는 다른 커맨드보다 우선이므로 여기서 종료(원하면)
            return;
        }


        //커맨드 발동
        if (/*animator.GetBool("NowAttack") == false &*/ (((bufferkeys.TryGetRear().keyData & (InputState.weekAttack | InputState.Shield | InputState.StrongAttack | InputState.Ultimate | InputState.Burst)) != 0) | actionDelay != 0))
        {
            actionDelay++;
            if (actionDelay >= 3)//3프레임 대기
            {
                actionDelay = 0;
                timingContol = 0;
                ActionSkill();
            }
        }

        //연계 커맨드 발동x
        if ((stateInfo.tagHash != GuardTagHash) && (stateInfo.tagHash != MoveTagHash) && (stateInfo.normalizedTime >= 1.0f)     //동작이 다 끝났거나
        || ((stateInfo.tagHash == GuardTagHash) && (((isNextSkill != null) ? isNextSkill.skillName : "Null") == "GuardDash"))   //다음 스킬이 가드 대쉬일때
        || ((((isNextSkill != null) ? isNextSkill.skillName : "Null") == "Burst")))                                           //다음 기술이 대쉬일때
        {
            if (isNextSkill != null)
            {
                Debug.Log($"도시테!!!!!!!!!!!{isNextSkill.skillName}");
                animator.Play(isNextSkill.skillName);
                if (isNextSkill.skillName == "GuardDash")
                {
                    playerManager.SetGuardGage(playerIndex, playerManager.GetGuardGage(playerIndex) - 330);
                }
                isNextSkill = null;
            }
            else
            {
                Debug.Log("!!!!!!!!!!!테시도");
                animator.SetBool("NowAttack", false);
                animator.SetTrigger("AttackEnded");
            }
        }


        //guard 해제
        if ((stateInfo.tagHash == GuardTagHash) & ((nowState & InputState.Shield) == 0))
        {
            animator.SetBool("NowAttack", false);
            animator.SetTrigger("AttackEnded");
        }
    }


    //입력 감지시 호출
    private void performInvoked(InputAction.CallbackContext context)
    {
        if (inputLocked) return; //송성현 :락이면 버퍼에 절대 쌓지 않음

        if (Enum.TryParse<InputState>(context.action.name, out InputState data))
        {
            nowState |= data;

            // Burst는 "눌린 순간"만 발동시키기 위해 플래그로 별도 보관
            if (data == InputState.Burst)
            {
                burstPressed = true;
            }
        }

        BufferClear(timingContol);
        TImeAttack(timingContol);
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
        TImeAttack(timingContol);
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
    public void EnableControl() //원래 모든 애니메이션 종료지점에 있었던 흔적기관
    {

    }

    public void TImeAttack(int time)//N프레임동안 입력하지 않으면 버퍼 초기화
    {
        int i = 3;
        if(i < time - bufferkeys.TryGetRear().timeData)
        {
            ClearBurstInputAndReservation();
        }
    }


    public void ActionSkill()
    {
        List<InputKey> bufferData = bufferkeys.ToList();
        bool found = false;
        Debug.Log(playerData);
        int direction = 0;
        List<Skill> unlocked = playerManager.GetUnlockedSkills(playerIndex);

        {
            if (playerManager == null) return;
            if (playerIndex < 0) return;
            if (unlocked == null) return;
        }
        if ((bufferData[0].keyData & InputState.Burst) != 0)
        {
            ClearBurstInputAndReservation();
            return;
        }



        foreach (Skill Skill in unlocked)
        {
            if (Skill == null) continue;

            List<InputKey> command = Skill.command;
            if (command == null || command.Count == 0) continue;

            for (int i = 0; i < Skill.LastAnime.Length; i++)
            {
                if ((animator.GetCurrentAnimatorStateInfo(0).IsName(Skill.LastAnime[i])))
                {
                    int count = command.Count - 1;

                    for (int j = 0; j <= bufferData.Count - 1; j++)
                    {
                        InputState changeState = bufferData[j].keyData;

                        switch (direction)
                        {
                            case 0:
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
                                break;

                            case 1:
                                break;

                            case 2:
                                changeState = changeState & ~(InputState.Right | InputState.Left);
                                changeState = (bufferData[j].keyData & InputState.Right) != 0 ? changeState | InputState.Left : changeState;
                                changeState = (bufferData[j].keyData & InputState.Left) != 0 ? changeState | InputState.Right : changeState;
                                break;
                        }

                        if (command[count].keyData != 0)
                        {
                            if ((command[count].keyData & changeState) == command[count].keyData)
                                count--;
                        }
                        else
                        {
                            if (changeState == 0)
                            {
                                count--;
                            }
                        }

                        if (count < 0)
                        {
                            found = true;
                            break;
                        }
                    }


                    if (found)
                    {
                        // ===== Ult 태그 스킬이면 "게이지 100일 때만" 발동 + 발동 시 0 소모 =====
                        bool isUltSkill = false;
                        if (command != null && command.Count > 0)
                        {
                            // 커맨드에 Ultimate 입력이 포함되어 있으면 Ult 스킬로 간주
                            // (InputKey는 동시타 비트도 가능하므로 &로 검사)
                            for (int k = 0; k < command.Count; k++)
                            {
                                if ((command[k].keyData & InputState.Ultimate) != 0)
                                {
                                    isUltSkill = true;
                                    break;
                                }
                            }
                        }

                        if (isUltSkill)
                        {
                            // 게이지 부족이면 발동/예약 모두 금지
                            if (!playerManager.TryConsumeUltimateAndActivate(playerIndex))
                            {
                                return;
                            }
                        }

                        // ===== 발동 처리 =====
                        if (animator.GetCurrentAnimatorStateInfo(0).tagHash == MoveTagHash)
                        {
                            
                            animator.CrossFade(Skill.skillName, 0.1f);
                            if(Skill.skillName== "GuardDash")
                            {
                                playerManager.SetGuardGage(playerIndex, playerManager.GetGuardGage(playerIndex) -330);
                            }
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

    // ==============================
    // Burst 실패/성공 시 입력 버퍼/상태 정리
    // ==============================
    private void ClearBurstInputAndReservation()
    {
        // 예약 발동 제거
        isNextSkill = null;

        // 상태에서 Burst 비트 제거
        nowState &= ~InputState.Burst;

        // 버퍼 비우기(버스트 입력이 남아서 재시도/예약되는 걸 방지)
        actionDelay = 0;
        timingContol = 0;

        if (bufferkeys != null)
        {
            while (!bufferkeys.is_empty())
                bufferkeys.DeleteFront();
        }
    }

}
