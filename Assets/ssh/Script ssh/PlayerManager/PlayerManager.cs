using System.Collections.Generic;
using System.Linq;//디버깅 테스트용
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Rendering.DebugUI;

public class PlayerManager : MonoBehaviour//플레이어 이동 및 애니메이션 전반
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private PlayerInput playerInput;

    [SerializeField] private Vector3 p1SpawnPos = new Vector3(-5f, 0f, 0f);
    [SerializeField] private Vector3 p2SpawnPos = new Vector3(5f, 0f, 0f);

    [Header("넉다운 스케일")]
    [SerializeField] private float KnockDownYscale = 0.5f;
    [SerializeField] private float KnockDownXscale = 1f;

    private bool shopLocked = false;
    private bool menuLocked = false; // 일시정지/결과 화면

    // 동적 관리 리스트
    public List<PlayerStruct> players = new List<PlayerStruct>();

    [SerializeField] public Skill[] DefaultSkills;


    // ===== 이동 / 점프 파라미터 =====
    [Header("Parameters")]
    [SerializeField] private float MaxMoveSpeed = 10f;//목표 최대속도
    [SerializeField] private float jumpStartForce = 20f;
    [SerializeField] private float jumpHoldForce = 35f;
    [SerializeField] private float maxRiseSpeed = 60f;
    [SerializeField] private float riseDamping = 20f;
    [SerializeField] private float maxJumpHoldTime = 2f;

    //Cinemachine target설정 구본훈
    public CinemachineTargetGroup targetGroup;

    // ===== Wall Jump Parameters =====
    [Header("Wall Jump")]
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private float wallCheckDistance = 0.25f;
    [SerializeField] private Vector2 wallCheckOffset = new Vector2(0.15f, 0.9f);

    // 벽점프 직후, 같은 프레임/짧은 시간에 벽 토큰이 바로 다시 충전되는 버그 방지
    [SerializeField] private float wallTokenRechargeLockSeconds = 0.15f;

    // ===== Wall Jump Velocity Fade (Inspector Curve) =====
    [SerializeField] private float wallJumpBoostDuration = 2f; // 2초
    [SerializeField] private AnimationCurve wallJumpBoostCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

    // 벽점프 순간에 주는 "부스트 속도" (이 값이 2초에 걸쳐 0으로 감쇠)
    [SerializeField] private float wallJumpBoostX = 18f;
    [SerializeField] private float wallJumpBoostY = 22f;

    [Header("이동 가속도")]
    [SerializeField] private float moveAccel = 80f;   // 가속
    [SerializeField] private float moveDecel = 100f;  // 감속(입력 없을 때)

    [Header("이동 반응(출발 최소 속도)")]
    [SerializeField] private float minStartSpeed = 5f;  // 입력 시작 순간 최소 |vx|

    [Header("Ultimate Gauge Gain")]
    [SerializeField, Range(0f, 20f)] private float ultGainOnHitPercent = 0.5f;   // 공격 적중(데미지 50%)
    [SerializeField, Range(0f, 20f)] private float ultGainOnGuardPercent = 1.0f; // 공격 가드(가드데미지 100%)
    [SerializeField, Range(0f, 20f)] private float ultGainOnDamagedPercent = 0.1f; // 피격(데미지 10%)

    // ===== Guard Break =====
    private Coroutine[] guardBreakRoutineByPlayer = new Coroutine[2];
    private const float GUARD_BREAK_SECONDS = 3f;


    #region Unity Lifecycle

    void Awake()
    {
        // 리스트로 통합 관리
        players.Clear();
        players.Add(CreatePlayer(p1SpawnPos, 0, "P1"));
        players.Add(CreatePlayer(p2SpawnPos, 1, "P2"));
    }

    void Update()
    {
        if (shopLocked || menuLocked)
            return;
        // 순회 업데이트(중복 제거)
        for (int i = 0; i < players.Count; i++)
        {
            PlayerStruct p = players[i];   // struct 복사본 (PlayerStruct를 class로 바꾸면 참조)
            UpdatePlayer(ref p, i);

            players[i] = p;                // 다시 저장
        }
        // ===== 디버그(테스트용): P1 / P2 스킬 리스트 상태 =====
        for (int i = 0; i < players.Count; i++)
        {
            var p = players[i];
            string skills = p.unlockedSkills == null
                ? "null"
                : string.Join(", ", p.unlockedSkills.Select(s => s.skillName));
        }
    }

    private void FixedUpdate()
    {
        for (int i = 0; i < 2; i++)
        {
            // 안전 클램프
            if (IsValidIndex(i))
            {
                int g = players[i].GuardGage;
                if (g < 0) players[i].GuardGage = 0;
                else if (g > 1000) players[i].GuardGage = 1000;
            }

            // ===== Guard Break 중: 가드게이지 0 유지 + 회복 금지 =====
            if (IsValidIndex(i) && players[i].isGuardBroken)
            {
                players[i].GuardGage = 0;
                continue;
            }

            if (IsVictimGuarding(i) == false && players[i].isControlAble == true)
            {
                if (players[i].guardGageDelayTime > 10)
                {
                    SetGuardGage(i, GetGuardGage(i) + 4);//가드게이지 자동 회복
                }
                else
                {
                    players[i].guardGageDelayTime++;
                }
            }
        }
    }


    #endregion

    #region Player Creation / Index / Sync

    public bool IsValidIndex(int index)//인덱스 맞는지
    {
        return index >= 0 && index < players.Count;
    }

    PlayerStruct CreatePlayer(Vector3 pos, int index, string actionMapName)//플레이어 생성
    {
        GameObject go = Instantiate(playerPrefab, pos, Quaternion.identity);
        targetGroup.AddMember(go.transform, 1f, 3f);
        //식별용 이름지정
        go.name = $"P{index + 1}";
        GroundChecker checker = go.GetComponent<GroundChecker>();
        checker.manager = this;
        checker.playerIndex = index;

        var map = playerInput.actions.FindActionMap(actionMapName);
        map.Enable();

        // ===== Player Color (P1=Orange, P2=Cyan) =====
        RendererColorSetManager colorSet = go.GetComponentInChildren<RendererColorSetManager>(true);
        if (colorSet != null)
        {
            // A/B는 알파가 자동으로 1로 고정되고, RGB 최소값도 NormalizeABColor에서 보정됨
            if (index == 0)
            {
                // P1 = 주황색
                colorSet.A.color = new Color(1f, 0.5f, 0f, 1f);
                colorSet.B.color = new Color(1f, 0.5f, 0f, 1f);

                // C는 트레일용(원하면 취향대로)
                colorSet.C.startColor = new Color(1f, 0.7f, 0.2f, 1f);
                colorSet.C.endColor = new Color(1f, 0.7f, 0.2f, 100f / 255f);
            }
            else
            {
                // P2 = 하늘색
                colorSet.A.color = new Color(0f, 0.5f, 1f, 1f);
                colorSet.B.color = new Color(0f, 0.5f, 1f, 1f);

                // C는 트레일용(원하면 취향대로)
                colorSet.C.startColor = new Color(0.2f, 0.7f, 1f, 1f);
                colorSet.C.endColor = new Color(0.2f, 0.7f, 1f, 100f / 255f);
            }

            colorSet.ApplyAll();
        }

        // ===== HurtBox 캐싱(넉다운 중 비활성) =====
        int hurtBoxLayer = LayerMask.NameToLayer("HurtBox");

        Collider2D[] allCols = go.GetComponentsInChildren<Collider2D>(true);
        List<Collider2D> hurtList = new List<Collider2D>();

        for (int i = 0; i < allCols.Length; i++)
        {
            if (allCols[i] == null) continue;

            // HurtBox 레이어만 수집
            if (allCols[i].gameObject.layer == hurtBoxLayer)
            {
                hurtList.Add(allCols[i]);
            }
        }

        PlayerStruct p = new PlayerStruct
        {
            //kubonhun added
            name = actionMapName,
            transform = go.transform,
            rb = go.GetComponent<Rigidbody2D>(),
            animator = go.GetComponent<Animator>(),

            up = map.FindAction("Up"),
            left = map.FindAction("Left"),
            right = map.FindAction("Right"),
            down = map.FindAction("Down"),
            jump = map.FindAction("Jump"),
            weekAttack = map.FindAction("weekAttack"),
            shield = map.FindAction("Shield"),
            strongAttack = map.FindAction("StrongAttack"),
            ultimate = map.FindAction("Ultimate"),
            burst = map.FindAction("Burst"),
            wallJumpToken = false,
            wallDir = 0,
            wallTokenLockTimer = 0f,
            isOnWall = false,
            guardGageDelayTime = 1000,


            Hp = 1000f,
            cost = 0,

            UltimateGauge = 0, // 최대 100
            GuardGage = 0, //최대 100

            isGrounded = false,
            isJumping = false,
            isControlAble = false,
            animElapsedTime = 0f,
            jumpTimer = 0f,
            wasGrounded = false,

            // ===== Hit / KnockDown State =====
            comboHitCount = 0,
            isKnockDown = false,
            hurtBoxes = hurtList.ToArray(),

            unlockedSkills = (DefaultSkills == null)
        ? new List<Skill>()
        : new List<Skill>(DefaultSkills) //기본 스킬 제외 처음엔 비어 있음

        };

        // 추가: 시작 시에도 기본 스킬 포함해서 정렬
        SortUnlockedSkillsByCommandLength(ref p);

        return p;
    }


    #endregion

    #region Movement / Animation Update

    // ================= Update =================
    void UpdatePlayer(ref PlayerStruct p, int playerIndex)//플러이어 갱신.(Update)
    {
        float xInput = 0f;
        bool downHeld = p.down.IsPressed();

        bool isCrouching = p.isControlAble && p.isGrounded && downHeld;
        p.animator.SetBool("IsCrouch", isCrouching);
        if (!(p.animator.GetBool("NowAttack")) | !(p.animator.GetBool("IsGrounded")))//공격중 정지용, 점프 중에는 정지 해제
        {
            // IsControl(현재 구조에서 조작 가능 여부 애니 파라미터)
            p.animator.SetBool("IsControl", p.isControlAble);

            // 조작 불가면 입력 기반 이동/점프는 막고, 애니 파라미터만 정리
            if (!p.isControlAble)
            {
                p.animator.SetFloat("MoveX", 0f);
                p.animator.SetFloat("AbsMoveX", 0f);
                //p.animator.SetBool("IsCrouch", false);
                p.animator.SetBool("IsGrounded", p.isGrounded);
                return;
            }

            // ===== 입력(좌/우) =====
            // 입력값은 '바라보는 방향' 전환에도 사용해야 하므로 따로 보관
            if (p.left.IsPressed()) xInput -= 1f;
            if (p.right.IsPressed()) xInput += 1f;

            // ===== 수직 입력 =====
            bool upHeld = p.up.IsPressed();

            bool jumpPressed = p.jump.WasPressedThisFrame();
            bool jumpHeld = p.jump.IsPressed();

            // ===== Crouch(앉기) =====
            // 조건: isControlAble==true 이면서, 지상에서, 아래키 홀드 중일 때만 진입/유지
            // 점프/공격은 가능해야 하므로 입력은 막지 않고, 이동만 막는다

            // ===== 이동 적용 (velocity 기반) =====
            float xMove = isCrouching ? 0f : xInput;

            // 벽점프 부스트 중에는 입력 영향 약화(원하면 0.3~0.6 튜닝)
            if (wallJumpBoostTimerByPlayer[playerIndex] > 0f)
            {
                xMove *= 0.5f;
            }

            // 목표 속도
            float targetVX = xMove * MaxMoveSpeed;
            // ===== 벽점프 X 부스트를 targetVX에 섞어서 보간 처리 =====
            if (wallJumpBoostTimerByPlayer[playerIndex] > 0f)
            {
                float duration = Mathf.Max(0.01f, wallJumpBoostDuration);

                // 진행도(0->1): 남은시간 기반
                float t01 = 1f - Mathf.Clamp01(wallJumpBoostTimerByPlayer[playerIndex] / duration);

                // 커브로 1 -> 0 감쇠
                float k = (wallJumpBoostCurve != null) ? wallJumpBoostCurve.Evaluate(t01) : (1f - t01);

                // targetVX에 추가 (즉시 velocity 발사 X)
                targetVX += wallJumpBoostBaseXByPlayer[playerIndex] * k;

                // 타이머 감소
                wallJumpBoostTimerByPlayer[playerIndex] -= Time.deltaTime;
                if (wallJumpBoostTimerByPlayer[playerIndex] < 0f) wallJumpBoostTimerByPlayer[playerIndex] = 0f;
            }


            // 현재 속도
            float curVX = p.rb.linearVelocity.x;

            // ===== 추가: 지상 전용 입력 시작 순간 최소 가속 =====
            // 공중에서는 절대 개입하지 않는다
            if (p.isGrounded && Mathf.Abs(xMove) > 0.01f && Mathf.Abs(curVX) < 0.01f)
            {
                float dir = Mathf.Sign(xMove);
                if (dir == 0f) dir = 1f;

                curVX = dir * minStartSpeed;
            }

            // 가속/감속 분리
            float accel = (Mathf.Abs(targetVX) > 0.01f) ? moveAccel : moveDecel;

            // 보간
            float newVX = Mathf.MoveTowards(
                curVX,
                targetVX,
                accel * Time.deltaTime
            );

            // y는 점프/중력이 담당
            p.rb.linearVelocity = new Vector2(newVX, p.rb.linearVelocity.y);


            // ===== 벽 토큰/벽 방향 갱신(공중에서 벽 접촉 시 1회 충전) =====
            UpdateWallTokenAndDir(ref p);

            // ===== 점프 처리 =====
            float vertical = 0f;
            if (jumpHeld) vertical = 1f;

            bool jumpStartedThisFrame = HandleJump(ref p, playerIndex, jumpPressed, jumpHeld, vertical);


            // MoveX
            // 앉은 상태에서는 Run으로 가지 않게 0으로 주는 편이 자연스럽다	
            float animMoveX = isCrouching ? 0f : xMove;

            p.animator.SetFloat("MoveX", animMoveX);
            p.animator.SetFloat("AbsMoveX", Mathf.Abs(animMoveX));//절대값

            // Ground
            p.animator.SetBool("IsGrounded", p.isGrounded);

            // Jump trigger: 점프가 실제로 시작된 프레임에만
            if (jumpStartedThisFrame)
            {
                p.animator.ResetTrigger("Jump");
                p.animator.SetTrigger("Jump");
                p.animator.SetBool("IsJumping", true);
            }

            // Jump 상태 플래그(애니용): 공중이면 true로 둠
            if (!p.isGrounded)
            {
                p.animator.SetBool("IsJumping", true);
            }
            else
            {
                p.animator.SetBool("IsJumping", false);
            }

            // ===== 착지 순간 감지 =====
            bool landedThisFrame = (!p.wasGrounded && p.isGrounded);
            if (landedThisFrame)
            {
                // 착지 시 점프 트리거/점프 상태 강제 제거
                p.animator.ResetTrigger("Jump");
                p.isJumping = false;
                p.wallJumpToken = false;
                p.wallDir = 0;

            }
            p.wasGrounded = p.isGrounded;
        }

        // 앉은 상태에서 "바라보는 방향"은 바뀌어야 함
        // 이동은 막았더라도 입력(xInput)이 있으면 플립은 수행
        // 공격중 플립을 막기 위해 루프에서 뺴둠
        if (p.animator.GetBool("IsGrounded") && !(p.animator.GetBool("NowAttack")))//플립(땅일때, 공격중일때)
        {
            if (xInput < -0.01f)
            {
                Vector3 s = p.transform.localScale;
                s.x = -Mathf.Abs(s.x);
                p.transform.localScale = s;
            }
            else if (xInput > 0.01f)
            {
                Vector3 s = p.transform.localScale;
                s.x = Mathf.Abs(s.x);
                p.transform.localScale = s;
            }
        }
    }
    bool HandleJump(ref PlayerStruct p, int playerIndex, bool jumpPressed, bool jumpHeld, float verticalInput)//점프 통제

    {
        bool started = false;

        bool jump = verticalInput > 0;
        bool down = verticalInput < 0;

        // ===== 벽점프(토큰 방식) =====
        if (jumpPressed && !p.isGrounded && p.wallJumpToken && p.wallDir != 0)
        {
            // 홀드 점프가 벽점프 이후에도 계속 먹지 않게 끊기
            p.isJumping = false;
            p.jumpTimer = maxJumpHoldTime; // 또는 0f 말고 max로 보내서 홀드 로직 즉시 종료

            float dir = -p.wallDir;

            // ===== X: 즉시 발사 금지 -> UpdatePlayer의 targetVX 보간에 맡김 =====
            wallJumpBoostBaseXByPlayer[playerIndex] = dir * wallJumpBoostX;
            wallJumpBoostTimerByPlayer[playerIndex] = wallJumpBoostDuration;

            // ===== Y: 점프 감각은 즉시 올려도 자연스러움 =====
            if (p.rb != null)
            {
                Vector2 v = p.rb.linearVelocity;

                // 기존 상승 중이면 유지, 낙하/약상승이면 최소 wallJumpBoostY까지 끌어올림
                v.y = Mathf.Max(v.y, wallJumpBoostY);

                p.rb.linearVelocity = v;
            }

            // 토큰 소모 + 재충전 락
            p.wallJumpToken = false;
            p.wallTokenLockTimer = wallTokenRechargeLockSeconds;

            // 벽점프 순간엔 점프 방향으로 플립(공중에서도)
            if (p.transform != null)
            {
                Vector3 s = p.transform.localScale;
                if (dir < 0f) s.x = -Mathf.Abs(s.x);
                else if (dir > 0f) s.x = Mathf.Abs(s.x);
                p.transform.localScale = s;
            }

            return true;
        }

        // 점프 시작: 지상에서 눌린 순간에만
        if (jumpPressed && p.isGrounded && !p.isJumping)
        {
            p.isJumping = true;
            p.jumpTimer = 0f;

            p.rb.linearVelocity = new Vector2(p.rb.linearVelocity.x, jumpStartForce);
            started = true;
        }

        // 홀드로 추가 상승(누르고 있는 동안만)
        if (jumpHeld && p.isJumping)
        {
            p.jumpTimer += Time.deltaTime;

            if (p.jumpTimer < maxJumpHoldTime)
            {
                float t = p.jumpTimer / maxJumpHoldTime;
                float force = Mathf.Lerp(jumpHoldForce, 0f, t);

                float y = Mathf.Min(
                    p.rb.linearVelocity.y + force * Time.deltaTime,
                    maxRiseSpeed
                );

                p.rb.linearVelocity = new Vector2(p.rb.linearVelocity.x, y);
            }
            else
            {
                p.isJumping = false;
            }
        }

        if (p.rb.linearVelocity.y > 0f)
        {
            p.rb.linearVelocity = new Vector2(
                p.rb.linearVelocity.x,
                Mathf.MoveTowards(p.rb.linearVelocity.y, 0f, riseDamping * Time.deltaTime)
            );
        }

        // 버튼을 떼면 홀드 점프 종료
        if (!jumpHeld)
        {
            p.isJumping = false;
        }

        return started;
    }

    #endregion

    #region Basic Player State API (Ground/HP/Cost)
    public void SetGrounded(int index, bool grounded)//grounded 초기화
    {
        if (!IsValidIndex(index)) return;

        PlayerStruct p = players[index];
        p.isGrounded = grounded;
        players[index] = p;
    }

    public float GetHp(int playerIndex)//HP값 Get
    {
        if (!IsValidIndex(playerIndex)) return 0f;
        return players[playerIndex].Hp;
    }

    public void SetHp(int playerIndex, float hp)//코스트값 초기세팅
    {
        if (!IsValidIndex(playerIndex)) return;

        PlayerStruct p = players[playerIndex];
        p.Hp = hp;
        players[playerIndex] = p;
    }

    public int GetCost(int playerIndex)//코스트 값 get
    {
        if (!IsValidIndex(playerIndex)) return 0;
        return players[playerIndex].cost;
    }

    public void AddCost(int playerIndex, int amount)//코스트 추가(패배시)
    {
        if (amount <= 0) return;
        if (!IsValidIndex(playerIndex)) return;

        PlayerStruct p = players[playerIndex];
        p.cost += amount;
        players[playerIndex] = p;
    }

    public bool TrySpendCost(int playerIndex, int amount)//코스트 소비
    {
        if (amount <= 0) return true;
        if (!IsValidIndex(playerIndex)) return false;

        PlayerStruct p = players[playerIndex];
        if (p.cost < amount) return false;

        p.cost -= amount;
        players[playerIndex] = p;
        return true;
    }
    #endregion

    #region Skill Unlock / Sorting / Read API
    // ===== 언락스킬 커맨드 길이 기반 정렬(긴 것 우선) =====
    private static int GetCommandCount(Skill s)//커맨드 개수 세기
    {
        if (s == null) return 0;

        // Skill의 Command 원소 개수 기준
        return (s.command == null) ? 0 : s.command.Count;
    }

    private static void SortUnlockedSkillsByCommandLength(ref PlayerStruct p)//커맨드 길이대로 언락스킬 정렬
    {
        if (p.unlockedSkills == null) return;

        // 1순위: 커맨드 길이(내림차순, 긴 것 먼저)
        // 2순위: 같은 길이면 이름으로(일관성 유지용)
        p.unlockedSkills = p.unlockedSkills
            .OrderByDescending(s => GetCommandCount(s))
            .ThenBy(s => s == null ? "" : s.skillName)
            .ToList();
    }

    // 구매=해금
    public bool UnlockSkill(int playerIndex, Skill skill)
    {
        if (skill == null) return false;
        if (!IsValidIndex(playerIndex)) return false;

        PlayerStruct p = players[playerIndex];

        if (p.unlockedSkills == null) p.unlockedSkills = new List<Skill>();
        if (p.unlockedSkills.Exists(s => s == skill)) return false;

        p.unlockedSkills.Add(skill);

        // 커맨드 긴 스킬이 먼저 비교되도록 정렬
        SortUnlockedSkillsByCommandLength(ref p);

        players[playerIndex] = p;

        return true;
    }

    // 상점/UI에서 플레이어의 해금 스킬 목록을 읽기 위한 용도
    public List<Skill> GetUnlockedSkills(int playerIndex)
    {
        if (!IsValidIndex(playerIndex)) return null;

        // struct 복사
        PlayerStruct p = players[playerIndex];

        return p.unlockedSkills;
    }
    #endregion

    #region Round Reset
    public void ResetPlayersForNewRound(float hpMax)
    {
        // 지난 라운드의 피격/넉다운/가드브레이크 루틴이 새 라운드로 넘어오지 않게 정리
        ResetCombatRoutines();

        // ===== 콤보 UI 즉시 리셋(라운드 완전 리셋 상황) =====
        if (comboTextManager != null)
        {
            comboTextManager.ResetComboImmediate();
        }

        // 기존 로직 그대로...
        for (int i = 0; i < players.Count; i++)
        {
            Vector3 spawnPos = Vector3.zero;

            if (i == 0) spawnPos = p1SpawnPos;
            else if (i == 1) spawnPos = p2SpawnPos;

            PlayerStruct p = players[i];
            ResetOne(ref p, spawnPos, hpMax);
            players[i] = p;
        }
    }


    private void ResetCombatRoutines()
    {
        StopAllCoroutines();

        for (int i = 0; i < 2; i++)
        {
            hitRoutineByPlayer[i] = null;
            knockDownRoutineByPlayer[i] = null;
            guardBreakRoutineByPlayer[i] = null;
            wallJumpBoostRoutineByPlayer[i] = null;
            wallJumpBoostTimerByPlayer[i] = 0f;
        }

        foreach (ProjectileObject projectile in FindObjectsByType<ProjectileObject>(FindObjectsSortMode.None))
        {
            Destroy(projectile.gameObject);
        }
    }

    private void ResetOne(ref PlayerStruct p, Vector3 spawnPos, float hpMax)//새라운드시 초기화할것들
    {
        p.isKnockDown = false;
        p.isGuardBroken = false;
        p.guardBreakTimer = 0f;
        p.comboHitCount = 0;
        SetHurtBoxesEnabled(ref p, true);

        if (p.transform != null)
        {
            p.transform.position = spawnPos;
        }

        if (p.rb != null)
        {
            p.rb.linearVelocity = Vector2.zero;
            p.rb.angularVelocity = 0f;
        }

        // ===== 라운드 시작 규칙 =====
        p.UltimateGauge = 0;     // 궁게이지 0
        p.GuardGage = 1000;      // 가드게이지 풀
        p.guardGageDelayTime = 0; // 라운드 시작 직후 회복 딜레이를 쓰고 싶으면 0, 즉시 회복 허용이면 1000으로

        p.Hp = hpMax;
        p.isGrounded = false;
        p.isJumping = false;
        p.isHiting = false;
        p.isControlAble = true;
        p.jumpTimer = 0f;
        p.wasGrounded = false;

        if (p.animator != null)
        {
            p.animator.Rebind();
            p.animator.Update(0f);
        }
    }

    #endregion

    #region Player Lookup / ActionMap/Animator Lookup
    public PlayerStruct? GetPlayerStruct(string PlayerName)
    {
        Debug.Log($"PlayerStruct실행되었나?{PlayerName}, Players의 길이{players.Count()}");
        for (int i = 0; IsValidIndex(i); i++)
        {
            Debug.Log(players[i].name);
        }
        return players.Find(p => p.name == PlayerName);
    }

    public InputActionMap GetPlayerActionmap(string name)
    {
        return playerInput.actions.FindActionMap(name);
    }
    // ===== Animator Lookup =====
    private Animator GetAnimatorByIndex(int playerIndex)
    {
        if (!IsValidIndex(playerIndex)) return null;

        // struct 복사본이지만 animator는 참조 타입이라 "읽기" 용도면 OK
        return players[playerIndex].animator;
    }
    #endregion

    #region Shop Lock / Input Lock
    // 일시정지/결과 화면 잠금. 상점 잠금과 따로 관리하고 속도는 건드리지 않는다.
    public void SetMenuLock(bool locked)
    {
        menuLocked = locked;
        ApplyInputLock();
    }

    private void ApplyInputLock()
    {
        InputManager[] ims = FindObjectsByType<InputManager>(FindObjectsSortMode.None);
        for (int i = 0; i < ims.Length; i++)
        {
            ims[i].SetInputLock(shopLocked || menuLocked);
        }
    }

    public void SetShopLock(bool locked)//상점열때 플레이어 정지하기 
    {
        shopLocked = locked;

        // 상점 락이면 입력 매니저도 같이 잠금(참조 누락 방지)
        ApplyInputLock();

        // 잠글 때는 즉시 관성 제거 + 물리 정지(원하면)
        if (locked)
        {
            for (int i = 0; i < players.Count; i++)
            {
                PlayerStruct p = players[i];
                if (p.rb != null)
                {
                    p.rb.linearVelocity = Vector2.zero;
                    p.rb.angularVelocity = 0f;
                }
                players[i] = p;
            }
        }
    }
    #endregion

    #region Hit / KnockDown Control
    // ===== Hit Control + Knockback  =====
    private Coroutine[] hitRoutineByPlayer = new Coroutine[2];//중복적용 막기
    private Coroutine[] knockDownRoutineByPlayer = new Coroutine[2];//넉다운 루틴 중복 방지

    // ===== KnockDown Clips =====
    private const string CLIP_HIT = "Hit";
    private const string CLIP_KD = "KnockDown";
    private const string CLIP_KD_MIDAIR = "KnockDown_MidAir";
    private const string CLIP_KD_FLOOR = "KnockDown_OnFloor";
    private const string CLIP_WAKEUP = "WakeUp";
    private const string CLIP_GB = "GuardBreak";

    // ===== KnockDown Params =====
    // 기존 hitStiffness 누적 임계값 방식 제거
    private const int COMBO_KNOCKDOWN_THRESHOLD = 10; // 콤보 10 누적 시 넉다운
    private const float KD_HIT_SHOW_TIME = 0f; // "피격(Hit) 출력(1f) 후 즉시 KnockDown"->사실 그런건 없다. 주석처리함. 이정도 메모리 낭비는 봐줘잉
    public void RequestHit(int victimIndex, int attackerIndex, int hitStiffness, float hitSlip, float attackerX, bool forceKnockDownSkill, float knockDownXscale, float knockDownYscale)
    {
        if (!IsValidIndex(victimIndex)) return;

        if (hitStiffness < 0) hitStiffness = 0;
        if (hitSlip < 0f) hitSlip = 0f;

        PlayerStruct p = players[victimIndex];

        // 이미 넉다운 중이면 추가 피격 처리 무시(요구사항: 넉다운 모든 클립 동안 HurtBox 사라짐)
        if (p.isKnockDown)
            return;

        // ===== 콤보 누적(조건1) =====
        // "경직(조작불가) 중에 피격되면 콤보 +1, 아니면 콤보를 1로 시작"
        bool wasStunned = !p.isControlAble; // 현재 이미 경직/가드경직 등으로 조작불가였는지
        if (wasStunned) p.comboHitCount += 1;
        else p.comboHitCount = 1;

        // 최대 10타 제한
        p.comboHitCount = Mathf.Clamp(p.comboHitCount, 0, COMBO_KNOCKDOWN_THRESHOLD);

        // ===== 콤보 UI 반영 =====
        bool willKnockDownByCombo = (p.comboHitCount >= COMBO_KNOCKDOWN_THRESHOLD);
        NotifyComboUI(p.comboHitCount, willKnockDownByCombo || forceKnockDownSkill);

        // 공격자 방향(플레이어 방향) 계산
        float attackerFacingDir = GetAttackerFacingDir(victimIndex, attackerX);

        // 즉시 저장
        players[victimIndex] = p;

        bool knockDownByCombo = willKnockDownByCombo;
        bool shouldKnockDown = knockDownByCombo || forceKnockDownSkill;

        // 기존 피격 루틴 중단(겹침 방지)
        if (hitRoutineByPlayer[victimIndex] != null)
        {
            StopCoroutine(hitRoutineByPlayer[victimIndex]);
            hitRoutineByPlayer[victimIndex] = null;
        }

        // 넉다운이면 넉다운 루틴 시작
        if (shouldKnockDown)
        {
            // 넉다운 루틴 중복 방지
            if (knockDownRoutineByPlayer[victimIndex] != null)
            {
                StopCoroutine(knockDownRoutineByPlayer[victimIndex]);
                knockDownRoutineByPlayer[victimIndex] = null;
            }

            float preHitTime = forceKnockDownSkill ? 0f : KD_HIT_SHOW_TIME;

            knockDownRoutineByPlayer[victimIndex] = StartCoroutine(
                KnockDownRoutine(victimIndex, preHitTime, hitSlip, attackerFacingDir, knockDownXscale, knockDownYscale)
            );

            return;
        }

        // 넉다운 아니면 일반 피격 처리
        hitRoutineByPlayer[victimIndex] = StartCoroutine(
            HitRoutine(victimIndex, hitStiffness, hitSlip, attackerFacingDir)
        );
    }


    private System.Collections.IEnumerator HitRoutine(int playerIndex, int hitStiffness, float hitSlip, float attackerFacingDir)//히트시 적용되는 루틴들(코루틴 사용함)
    {
        PlayerStruct p = players[playerIndex];

        // 조작 불가
        p.isControlAble = false;

        // Hit 애니메이션 강제 재생
        if (p.animator != null)
        {
            p.animator.SetBool("NowAttack", false);
            p.animator.CrossFade(CLIP_HIT, 0f);
        }

        // 넉백 적용(1회)
        ApplyHitSlip(ref p, hitSlip, attackerFacingDir);

        players[playerIndex] = p;

        // 피격 경직 시간 대기(프레임 기준)
        for (int i = 0; i < hitStiffness; i++)
            yield return new WaitForFixedUpdate();

        // 경직 풀리면 comboHitCount = 0
        p.comboHitCount = 0;
        players[playerIndex] = p;

        // 콤보 끊김 → UI 리셋
        if (comboTextManager != null)
        {
            comboTextManager.BreakCombo();
        }


        // 조작 가능 복귀
        p.isControlAble = true;

        players[playerIndex] = p;

        // NowAttack 복귀는 InputManager에 맡김(EnableControl -> NowAttack 코루틴)
        if (p.transform != null)
        {
            if (p.animator != null) p.animator.SetTrigger("AttackEnded");
        }

        hitRoutineByPlayer[playerIndex] = null;
    }

    [Header("넉다운 전환 임계값")]
    private float kd_LieDownSpeedThreshold = 15f; // 이 이하로 느려지면 눕기 전환(튜닝)
    private float kd_MinMidAirTime = 0.12f;        // 너무 즉시 눕는 것 방지(튜닝)
    private float kd_MaxMidAirTime = 2.0f;         // 혹시 공중에서 멈추는 버그 방지(안전장치)


    // ===== KnockDown =====
    private System.Collections.IEnumerator KnockDownRoutine(int playerIndex, float preHitTime, float knockBack, float attackerFacingDir, float knockDownXscale, float knockDownYscale)
    {
        PlayerStruct p = players[playerIndex];

        // 넉다운 진입
        p.isKnockDown = true;
        p.isControlAble = false;

        // 넉다운 동안 HurtBox 제거
        SetHurtBoxesEnabled(ref p, false);

        players[playerIndex] = p;

        // 1) 피격 직후 Hit 출력
        if (p.animator != null)
        {
            p.animator.SetBool("NowAttack", false);
            p.animator.CrossFade(CLIP_HIT, 0f);
        }

        // preHitTime 만큼 대기
        if (preHitTime > 0f)
            yield return new WaitForSeconds(preHitTime);

        // 2) KnockDown 클립으로 전환 및 공중으로 날아가기 시작
        if (p.animator != null)
        {
            p.animator.CrossFade(CLIP_KD, 0f);
        }

        // 포물선 비행 초기속도 적용
        ApplyKnockDownLaunch(ref p, knockBack, attackerFacingDir, knockDownXscale, knockDownYscale);


        players[playerIndex] = p;

        // 3) 공중 상태에서는 KnockDown_MidAir 재생
        float midAirTimer = 0f;

        while (true)
        {
            p = players[playerIndex];

            // 넉다운 중에는 컨트롤 불가 유지
            p.isControlAble = false;

            // 현재 비행 속도(2D)
            float speed = 0f;
            if (p.rb != null)
                speed = p.rb.linearVelocity.magnitude;

            // MidAir 애니 재생(속도가 충분히 줄어들기 전까지 유지)
            if (p.animator != null)
                p.animator.CrossFade(CLIP_KD_MIDAIR, 0.05f);

            players[playerIndex] = p;


            // 최소 MidAir 시간 누적
            midAirTimer += Time.fixedDeltaTime;

            // 1) 최소 시간 지나고
            // 2) 속도가 임계값 이하로 떨어지면
            // 눕기(OnFloor)로 넘어감
            if (midAirTimer >= kd_MinMidAirTime && speed <= kd_LieDownSpeedThreshold)
                break;

            // 안전장치: 너무 오래 떠있으면 강제 전환
            if (midAirTimer >= kd_MaxMidAirTime)
                break;

            yield return new WaitForFixedUpdate();
        }


        // 4) 바닥에 닿을 경우 KnockDown_OnFloor
        p = players[playerIndex];
        if (p.animator != null)
            p.animator.CrossFade(CLIP_KD_FLOOR, 0.05f);

        players[playerIndex] = p;

        // OnFloor 클립 재생 후 WakeUp 전환
        // 애니 길이를 정확히 쓰려면 클립 길이를 읽어야 하지만, 일단 0.6초 기본값으로 둠(원하면 조정)
        yield return new WaitForSeconds(1.1f);

        p = players[playerIndex];
        if (p.animator != null)
            p.animator.CrossFade(CLIP_WAKEUP, 0f);

        players[playerIndex] = p;

        // WakeUp 애니메이션 클립 길이만큼 대기
        float wakeUpLength = GetAnimationClipLength(p.animator, CLIP_WAKEUP);

        // 혹시 못 찾았을 경우를 대비한 최소 안전값
        if (wakeUpLength <= 0f)
            wakeUpLength = 0.3f;

        yield return new WaitForSeconds(wakeUpLength);

        // ===== 넉다운 종료 =====
        p = players[playerIndex];

        // comboHitCount 정리
        p.comboHitCount = 0;

        // HurtBox 복구
        SetHurtBoxesEnabled(ref p, true);

        // 상태 복구
        p.isKnockDown = false;
        p.isControlAble = true;
        players[playerIndex] = p;

        // 넉다운 끝났으니 콤보 리셋
        if (comboTextManager != null)
        {
            comboTextManager.BreakCombo();
        }


        // NowAttack 복귀는 InputManager에 맡김
        if (p.transform != null)
        {
            InputManager im = p.transform.GetComponent<InputManager>();
            if (im != null)
            {
                im.EnableControl();
            }
            else
            {
                if (p.animator != null) p.animator.SetBool("NowAttack", true);
            }
        }
        knockDownRoutineByPlayer[playerIndex] = null;
    }

    // hitBox로부터 충돌 보고를 받아서, 가드 판정/데미지/게이지/경직/넉백/넉다운까지 전부 처리
    public void HandleHitboxCollision(hitBox hb, int victimIndex, int attackerIndex, float attackerX)
    {
        // 궁극기 피해 여부(궁극기로 인한 피해는 자원 획득 불가)
        bool isUltDamage = hb.isUltimateSkill; // hitBox에 bool 추가 필요

        if (hb == null) return;
        if (!IsValidIndex(victimIndex)) return;

        // ===== 추가: 히트 시 "적이 있는 방향"으로 바라보기 =====
        FaceVictimTowardAttacker(victimIndex, attackerIndex, attackerX);


        // 1) Guard 판정
        if (IsVictimGuarding(victimIndex))
        {
            // ===== 가드 데미지(스케일) =====
            int guardedDamage = Mathf.RoundToInt(hb.Damage * hb.Guard_Damage_Scale);
            if (guardedDamage < 1) guardedDamage = 1;

            SetHp(victimIndex, GetHp(victimIndex) - guardedDamage);

            // ===== 가드 경직(데미지 기반) =====
            int appliedGuardStiffness = Mathf.RoundToInt(hb.Damage * hb.Guard_Stiff_Scale);
            if (appliedGuardStiffness < 1) appliedGuardStiffness = 1;

            // ===== UltimateGauge 획득: 공격자가 획득(가드 데미지 비례 100%) =====
            // 궁극기 피해로 인한 획득 불가 규칙이 "가드"에도 적용되는지 애매하지만,
            // 네 문장 그대로면 "궁극기로 인한 피해는 획득 불가"니까 가드에서도 막는게 일관적임.
            if (attackerIndex >= 0)
            {
                if (!isUltDamage)
                {
                    int gain = Mathf.FloorToInt(guardedDamage * ultGainOnGuardPercent);
                    if (gain > 0) AddUltimateGauge(attackerIndex, gain);
                }
            }


            // ===== 가드 경직 요청 =====
            RequestGuardStiffness(victimIndex, appliedGuardStiffness);

            Debug.Log($"[GUARD] 데미지 {guardedDamage}, 가드경직 {appliedGuardStiffness}");
            return;
        }

        // 2) 일반 피격 처리
        int appliedStiffness = Mathf.RoundToInt(hb.Damage * hb.stiffnessScaleFromDamage);
        float appliedKnockBack = hb.Damage * hb.knockbackScaleFromDamage;

        if (appliedStiffness < 1) appliedStiffness = 1;

        SetHp(victimIndex, GetHp(victimIndex) - hb.Damage);
        Debug.Log($"체력은 {GetHp(victimIndex)}");
        Debug.Log($"{victimIndex} + 가  + {hb.Damage} + 의 데미지를 입었습니다");

        // UltimateGauge: 피격, 혹은 공격 적중 시 증가(최대 1000)
        // - 궁극기로 인한 피해는 자원 획득 불가

        if (!isUltDamage)
        {
            // 피격자(맞는 쪽): 데미지 비례 10%
            int victimGain = Mathf.FloorToInt(hb.Damage * ultGainOnDamagedPercent);
            if (victimGain > 0) AddUltimateGauge(victimIndex, victimGain);

            // 공격자(때린 쪽): 데미지 비례 50%
            if (attackerIndex >= 0)
            {
                int atkGain = Mathf.FloorToInt(hb.Damage * ultGainOnHitPercent);
                if (atkGain > 0) AddUltimateGauge(attackerIndex, atkGain);
            }
        }

        // 피격 연출 요청(조작불가 통제는 PlayerManager가 전담)
        // 넉다운 스케일도 hitBox에서 가져와서 전달
        RequestHit(victimIndex, attackerIndex, appliedStiffness, appliedKnockBack, attackerX, hb.isKnockDownSkill, hb.KnockDownXscale, hb.KnockDownYscale);
    }

    #endregion

    #region Hit / KnockDown Helpers
    private void SetHurtBoxesEnabled(ref PlayerStruct p, bool enabled)
    {
        if (p.hurtBoxes == null) return;

        for (int i = 0; i < p.hurtBoxes.Length; i++)
        {
            if (p.hurtBoxes[i] == null) continue;
            p.hurtBoxes[i].enabled = enabled;
        }
    }

    // 넉다운 포물선
    private void ApplyKnockDownLaunch(ref PlayerStruct p, float knockBack, float attackerFacingDir, float knockDownXscale, float knockDownYscale)
    {
        if (p.rb == null) return;
        if (knockBack <= 0f) return;

        float dir = Mathf.Sign(attackerFacingDir);
        if (dir == 0f) dir = 1f;

        float vx = dir * knockBack * knockDownXscale;
        float vy = knockBack * knockDownYscale;

        p.rb.linearVelocity = Vector2.zero;
        p.rb.angularVelocity = 0f;

        p.rb.linearVelocity = new Vector2(vx, vy);
    }

    // attackerX(히트박스/공격자 근처 X)를 이용해서 "공격자 플레이어"를 찾고 방향을 반환
    private float GetAttackerFacingDir(int victimIndex, float attackerX)
    {
        int attackerIndex = -1;
        float bestDist = float.MaxValue;

        for (int i = 0; i < players.Count; i++)
        {
            if (i == victimIndex) continue;

            Transform t = players[i].transform;
            if (t == null) continue;

            float d = Mathf.Abs(t.position.x - attackerX);
            if (d < bestDist)
            {
                bestDist = d;
                attackerIndex = i;
            }
        }

        // fallback: 못 찾으면 기본 +1
        if (attackerIndex < 0) return 1f;

        Transform atkT = players[attackerIndex].transform;
        if (atkT == null) return 1f;

        float dir = Mathf.Sign(atkT.localScale.x);
        if (dir == 0f) dir = 1f;
        return dir;
    }
    private void ApplyHitSlip(ref PlayerStruct p, float hitSlip, float attackerFacingDir)//히트 넉백 적용
    {
        if (p.rb == null) return;
        if (hitSlip <= 0f) return;

        float dir = Mathf.Sign(attackerFacingDir);
        if (dir == 0f) dir = 1f;

        // 기존 x 속도는 덮어쓰고, y는 유지 (원하면 y도 같이 조정 가능)
        Vector2 v = p.rb.linearVelocity;
        v.x = dir * hitSlip;
        p.rb.linearVelocity = v;
    }
    private float GetAnimationClipLength(Animator animator, string clipName)
    {
        if (animator == null) return 0f;
        if (animator.runtimeAnimatorController == null) return 0f;

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].name == clipName)
                return clips[i].length;
        }

        return 0f;
    }

    // attackerX(히트박스/공격자 근처 X)를 이용해서 "공격자 인덱스" 찾기
    private int GetAttackerIndexByX(int victimIndex, float attackerX)
    {
        int attackerIndex = -1;
        float bestDist = float.MaxValue;

        for (int i = 0; i < players.Count; i++)
        {
            if (i == victimIndex) continue;

            Transform t = players[i].transform;
            if (t == null) continue;

            float d = Mathf.Abs(t.position.x - attackerX);
            if (d < bestDist)
            {
                bestDist = d;
                attackerIndex = i;
            }
        }

        return attackerIndex;
    }

    // ComboText UI 통지
    [SerializeField] private ComboTextManager comboTextManager;

    private void NotifyComboUI(int combo, bool endByKnockDown)
    {
        if (comboTextManager == null) return;

        comboTextManager.SetCombo(combo, endByKnockDown);
    }

    // Face to Enemy (Hit Direction)
    // - 피격/가드 발생 시 "적이 있는 방향"으로 바라보게 강제
    // - attackerIndex를 우선 사용하고, 실패하면 attackerX로 보정 가능
    private void FaceVictimTowardAttacker(int victimIndex, int attackerIndex, float attackerX)
    {
        if (!IsValidIndex(victimIndex)) return;

        PlayerStruct v = players[victimIndex];
        if (v.transform == null) return;

        float dir = 0f;

        // 1) attackerIndex가 유효하면 위치 기반으로 계산
        if (IsValidIndex(attackerIndex) && players[attackerIndex].transform != null)
        {
            float ax = players[attackerIndex].transform.position.x;
            float vx = v.transform.position.x;
            dir = Mathf.Sign(ax - vx);
        }
        else
        {
            // 2) fallback: attackerX(히트박스 루트 X 등)로 계산
            float vx = v.transform.position.x;
            dir = Mathf.Sign(attackerX - vx);
        }

        // 같은 위치면 방향 유지
        if (Mathf.Abs(dir) < 0.01f) return;

        Vector3 s = v.transform.localScale;
        if (dir < 0f) s.x = -Mathf.Abs(s.x);
        else s.x = Mathf.Abs(s.x);
        v.transform.localScale = s;

        // struct 반영
        players[victimIndex] = v;
    }

    #endregion

    #region UltimateGauge API
    public int GetUltimateGauge(int playerIndex)//UltimateGauge get
    {
        if (!IsValidIndex(playerIndex)) return 0;
        return players[playerIndex].UltimateGauge;
    }

    public void SetUltimateGauge(int playerIndex, int value)//UltimateGauge set
    {
        if (!IsValidIndex(playerIndex)) return;

        PlayerStruct p = players[playerIndex];
        p.UltimateGauge = Mathf.Clamp(value, 0, 1000);
        players[playerIndex] = p;
    }

    public void AddUltimateGauge(int playerIndex, int amount)//UltimateGauge add
    {
        if (!IsValidIndex(playerIndex)) return;
        if (amount == 0) return;

        PlayerStruct p = players[playerIndex];
        p.UltimateGauge = Mathf.Clamp(p.UltimateGauge + amount, 0, 1000);
        players[playerIndex] = p;
    }


    // - Ultimate 사용 조건(게이지 100일 때만 발동) + 발동 시 0으로 소모
    // - InputManager가 호출할 수 있도록 public 함수 제공
    // ==============================

    // PlayerManager 클래스 내부 아무 곳에나 추가
    public bool TryConsumeUltimateAndActivate(int playerIndex)
    {
        if (!IsValidIndex(playerIndex)) return false;

        // 최대일 때만 사용 가능
        if (players[playerIndex].UltimateGauge < 1000)
            return false;

        // 모두 소모
        SetUltimateGauge(playerIndex, 0);
        return true;
    }

    public int GetUltimateStack(int playerIndex)
    {
        if (!IsValidIndex(playerIndex)) return 0;

        int g = players[playerIndex].UltimateGauge;

        int stack = g / 200;
        if (stack < 0) stack = 0;
        if (stack > 5) stack = 5;
        return stack;
    }

    #endregion

    #region Guard

    public int GetGuardGage(int playerIndex) //가드게이지 get
    {
        if (!IsValidIndex(playerIndex)) return 0;
        return players[playerIndex].GuardGage;
    }

    public void SetGuardGage(int playerIndex, int value) //가드게이지 set
    {
        if (!IsValidIndex(playerIndex)) return;
        players[playerIndex].GuardGage = Mathf.Clamp(value, 0, 1000);
    }

    private void StartGuardBreak(int victimIndex)//가드브레이크 시작
    {
        if (!IsValidIndex(victimIndex)) return;

        // 이미 가드브레이크 중이면 3초 갱신
        if (guardBreakRoutineByPlayer[victimIndex] != null)
        {
            StopCoroutine(guardBreakRoutineByPlayer[victimIndex]);
            guardBreakRoutineByPlayer[victimIndex] = null;
        }

        PlayerStruct p = players[victimIndex];

        p.isGuardBroken = true;
        p.guardBreakTimer = GUARD_BREAK_SECONDS;

        // 3초간 조작 불가
        p.isControlAble = false;

        // 가드게이지는 0으로 고정
        p.GuardGage = 0;

        // 가드 회복 딜레이도 초기화(끝나자마자 바로 차는 느낌 방지)
        p.guardGageDelayTime = 0;

        // 애니: 임시로 넉다운 클립 사용(단, isKnockDown은 건드리지 않음 / HurtBox도 끄지 않음)
        if (p.animator != null)
        {
            p.animator.SetBool("NowAttack", false);
            p.animator.CrossFade(CLIP_GB, 0f);
        }

        players[victimIndex] = p;

        guardBreakRoutineByPlayer[victimIndex] = StartCoroutine(Co_GuardBreak(victimIndex));
    }

    private System.Collections.IEnumerator Co_GuardBreak(int victimIndex)
    {
        float t = GUARD_BREAK_SECONDS;

        while (t > 0f)
        {
            if (!IsValidIndex(victimIndex)) yield break;

            PlayerStruct p = players[victimIndex];

            // 상태 유지
            p.isGuardBroken = true;
            p.isControlAble = false;
            p.GuardGage = 0;

            p.guardBreakTimer = t;

            // 애니가 다른 곳에서 바뀌어도 KD 유지(원치 않으면 이 블록은 제거 가능)
            if (p.animator != null)
            {
                p.animator.SetBool("NowAttack", false);
            }

            players[victimIndex] = p;

            t -= Time.deltaTime;
            yield return null;
        }

        if (!IsValidIndex(victimIndex)) yield break;

        // ===== 종료: GoIdle =====
        {
            PlayerStruct p = players[victimIndex];

            p.isGuardBroken = false;
            p.guardBreakTimer = 0f;

            // 조작 가능 복귀
            p.isControlAble = true;

            // GoIdle
            if (p.animator != null)
            {
                p.animator.SetBool("GoIdle", true);
                p.animator.SetBool("NowAttack", false);
                p.animator.CrossFade("Idle", 0.05f);
            }

            players[victimIndex] = p;
        }

        guardBreakRoutineByPlayer[victimIndex] = null;
    }


    public bool IsVictimGuarding(int playerIndex)//가드중인지 를 플레이어한테 돌려줌
    {
        Animator anim = GetAnimatorByIndex(playerIndex);
        if (anim == null) return false;

        AnimatorStateInfo s = anim.GetCurrentAnimatorStateInfo(0);

        return s.IsName("Guard")
            || s.IsName("Crouch_Guard");
    }
    // 가드 경직 요청 
    public void RequestGuardStiffness(int victimIndex, int guardStiffness)
    {
        if (!IsValidIndex(victimIndex)) return;
        if (guardStiffness < 1) guardStiffness = 1;

        // 가드게이지 감소
        SetGuardGage(victimIndex, GetGuardGage(victimIndex) - (guardStiffness * 10));//가드게이지 깎이는 수치

        // ===== Guard Break 조건: 가드게이지가 0이 된 순간 =====
        if (GetGuardGage(victimIndex) <= 0)
        {
            SetGuardGage(victimIndex, 0);
            StartGuardBreak(victimIndex);
            return;
        }

        // 가드브레이크가 아니라면 기존 가드 경직
        StartCoroutine(Co_GuardStun(victimIndex, guardStiffness));
    }


    private System.Collections.IEnumerator Co_GuardStun(int victimIndex, int guardStiffness)
    {
        PlayerStruct p = players[victimIndex];

        // ===== 조작 불가 시작 =====
        p.isControlAble = false;

        // Guard 상태 유지 (Hit 애니로 안 바꿈)
        if (p.animator != null)
        {
            p.animator.SetBool("NowAttack", false);
        }

        players[victimIndex] = p;

        // ===== 가드 경직 시간 (프레임 기준) =====
        for (int i = 0; i < guardStiffness; i++)
            yield return new WaitForFixedUpdate();

        // 조작 가능 복귀
        p.isControlAble = true;
        players[victimIndex] = p;

        // 콤보 끊김
        if (comboTextManager != null)
        {
            comboTextManager.BreakCombo();
        }

        // NowAttack 복귀는 기존 Hit / KnockDown과 동일하게 InputManager에 위임
        if (p.transform != null)
        {
            InputManager im = p.transform.GetComponent<InputManager>();
            if (im != null)
            {
                im.EnableControl();
            }
            else
            {
                if (p.animator != null)
                    p.animator.SetBool("NowAttack", true);
            }
        }
    }
    #endregion

    #region Command Customize (Reduce)

    private const int COMMAND_STAGE0_COUNT = 1; // 버튼 only
    private const int COMMAND_STAGE1_COUNT = 2; // 방향 1 + 버튼
    private const int COMMAND_STAGE2_COUNT = 4; // 방향 3 + 버튼
    private const int COMMAND_STAGE3_COUNT = 6; // 방향 5 + 버튼

    // 기본스킬(커스텀 금지) 판정: DefaultSkills에 들어있으면 true
    // 클론이면 baseSkill(원본)을 기준으로 비교
    private bool IsDefaultSkillForPlayer(int playerIndex, Skill skill)
    {
        if (skill == null) return true;
        if (DefaultSkills == null) return false;

        Skill root = (skill.baseSkill != null) ? skill.baseSkill : skill;

        for (int i = 0; i < DefaultSkills.Length; i++)
        {
            if (DefaultSkills[i] == root) return true;
        }
        return false;
    }

    // 버튼 비트가 포함되어 있으면 트리거(버튼)로 인정
    private bool HasButtonFlag(InputState data)
    {
        if ((data & InputState.weekAttack) != 0) return true;
        if ((data & InputState.StrongAttack) != 0) return true;
        if ((data & InputState.Shield) != 0) return true;
        if ((data & InputState.Ultimate) != 0) return true;
        if ((data & InputState.Burst) != 0) return true;
        return false;
    }

    private int GetStageFromCount(int count)
    {
        if (count == COMMAND_STAGE0_COUNT) return 0;
        if (count == COMMAND_STAGE1_COUNT) return 1;
        if (count == COMMAND_STAGE2_COUNT) return 2;
        if (count == COMMAND_STAGE3_COUNT) return 3;
        return -1;
    }

    // 중복 비교용: "원소 단위"로 완전히 같은지
    private bool CommandEquals(List<InputKey> a, List<InputKey> b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;
        if (a.Count != b.Count) return false;

        for (int i = 0; i < a.Count; i++)
        {
            if (a[i].keyData != b[i].keyData) return false;
        }
        return true;
    }

    // 현재 커맨드에서 "앞 2개를 제거"한 결과 커맨드를 만들 수 있는지
    // 마지막 트리거(버튼)는 삭제 불가
    private bool TryBuildReducedCommand(List<InputKey> currentCommand, out List<InputKey> reduced)
    {
        reduced = null;

        if (currentCommand == null) return false;

        // 앞에서 2개 제거하려면 최소 3개(방향2 + 버튼) 이상
        if (currentCommand.Count < 3) return false;

        // 마지막은 버튼 입력을 포함해야 함
        InputKey last = currentCommand[currentCommand.Count - 1];
        if (!HasButtonFlag(last.keyData)) return false;

        // 앞 2개 제거
        reduced = currentCommand.GetRange(2, currentCommand.Count - 2);

        if (reduced == null || reduced.Count < 1) return false;

        // 줄인 커맨드도 마지막은 버튼이어야 함
        InputKey reducedLast = reduced[reduced.Count - 1];
        if (!HasButtonFlag(reducedLast.keyData)) return false;

        // 단계 강제(0~3단계)
        int stage = GetStageFromCount(currentCommand.Count);
        int reducedStage = GetStageFromCount(reduced.Count);
        if (stage < 0 || stage > 3) return false;
        if (reducedStage < 0 || reducedStage > 3) return false;

        return true;
    }

    // 특정 플레이어에서 reducedCommand가 다른 스킬과 중복되는지 검사
    private bool WouldDuplicateAfterReduce(int playerIndex, Skill targetSkill, List<InputKey> reducedCommand)
    {
        if (!IsValidIndex(playerIndex)) return true;

        PlayerStruct p = players[playerIndex];
        if (p.unlockedSkills == null) return false;

        for (int i = 0; i < p.unlockedSkills.Count; i++)
        {
            Skill other = p.unlockedSkills[i];
            if (other == null) continue;
            if (other == targetSkill) continue;

            if (CommandEquals(other.command, reducedCommand))
                return true;
        }

        return false;
    }

    // 상점에 보여줄 "커맨드 줄이기" 후보 리스트 생성
    public List<Skill> GetReducibleSkillsForShop(int playerIndex)
    {
        List<Skill> result = new List<Skill>();
        if (!IsValidIndex(playerIndex)) return result;

        PlayerStruct p = players[playerIndex];
        if (p.unlockedSkills == null) return result;

        for (int i = 0; i < p.unlockedSkills.Count; i++)
        {
            Skill s = p.unlockedSkills[i];
            if (s == null) continue;

            // 기본스킬은 커스텀 불가
            if (IsDefaultSkillForPlayer(playerIndex, s))
                continue;

            // 언락되어 있어야만 후보

            if (!TryBuildReducedCommand(s.command, out var reduced))
                continue;

            // 중복 커맨드가 생기면 상점에 등장하지 않음
            if (WouldDuplicateAfterReduce(playerIndex, s, reduced))
                continue;

            result.Add(s);
        }

        return result;
    }

    // 실제 적용부분: ScriptableObject.Instantiate로 클론을 만들고 unlockedSkills의 항목을 교체
    public bool ApplyReduceCommand(int playerIndex, Skill targetSkill)
    {
        if (!IsValidIndex(playerIndex)) return false;
        if (targetSkill == null) return false;

        // 기본스킬 커스텀 불가
        if (IsDefaultSkillForPlayer(playerIndex, targetSkill))
            return false;

        PlayerStruct p = players[playerIndex];
        if (p.unlockedSkills == null) return false;

        int idx = p.unlockedSkills.IndexOf(targetSkill);
        if (idx < 0) return false; // 언락 안된 스킬은 불가

        if (!TryBuildReducedCommand(targetSkill.command, out var reduced))
            return false;

        if (WouldDuplicateAfterReduce(playerIndex, targetSkill, reduced))
            return false;

        // ===== 클론 생성 + 커맨드 교체 =====
        Skill clone = ScriptableObject.Instantiate(targetSkill);

        // 원본 추적 targetSkill이 이미 클론이면 baseSkill을 유지, 아니면 자기 자신이 원본
        clone.baseSkill = (targetSkill.baseSkill != null) ? targetSkill.baseSkill : targetSkill;

        // 커맨드만 줄인 버전으로 교체
        clone.command = reduced;

        // 리스트 항목을 클론으로 교체
        p.unlockedSkills[idx] = clone;

        // 커맨드 긴 스킬이 먼저 비교되도록 정렬(기존 함수 그대로 사용)
        SortUnlockedSkillsByCommandLength(ref p);

        players[playerIndex] = p;
        return true;
    }

    #endregion

    #region wall jump
    // ===== Wall Jump Boost Routine =====
    private Coroutine[] wallJumpBoostRoutineByPlayer = new Coroutine[2];

    // ===== Wall Jump Boost (X is blended into targetVX) =====
    private float[] wallJumpBoostTimerByPlayer = new float[2];
    private float[] wallJumpBoostBaseXByPlayer = new float[2];

    private void UpdateWallTokenAndDir(ref PlayerStruct p)
    {
        // 타이머 감소
        if (p.wallTokenLockTimer > 0f)
        {
            p.wallTokenLockTimer -= Time.deltaTime;
            if (p.wallTokenLockTimer < 0f) p.wallTokenLockTimer = 0f;
        }

        // 지상에서는 벽 관련 상태 초기화
        if (p.isGrounded)
        {
            p.wallJumpToken = false;
            p.wallDir = 0;
            p.isOnWall = false;
            return;
        }

        if (p.transform == null) return;

        Vector2 origin = (Vector2)p.transform.position + wallCheckOffset;

        bool hitLeft = Physics2D.Raycast(origin, Vector2.left, wallCheckDistance, wallMask);
        bool hitRight = Physics2D.Raycast(origin, Vector2.right, wallCheckDistance, wallMask);

        bool onWall = (hitLeft || hitRight);
        p.isOnWall = onWall;

        // 벽에서 떨어지면 토큰 무조건 제거
        if (!onWall)
        {
            p.wallJumpToken = false;
            p.wallDir = 0;
            return;
        }

        // 여기부터는 onWall == true 인 경우만

        // 벽 방향 저장
        if (hitLeft) p.wallDir = -1;
        else if (hitRight) p.wallDir = 1;

        // 벽에 붙어 있는 동안은 토큰 유지/충전 (락이 풀렸을 때만)
        if (p.wallTokenLockTimer <= 0f)
        {
            p.wallJumpToken = true;
        }
        else
        {
            // 락 중이면 벽에 있어도 토큰은 false로 유지(연속 벽점프 방지)
            p.wallJumpToken = false;
        }
    }
	#endregion

	#region burst
	// Burst Cost
	// - 조건: UltimateGauge >= 600
	// - 소모: UltimateGauge -600, GuardGage = 0(전량 소모)
	public bool TryConsumeForBurst(int playerIndex)
    {
        if (!IsValidIndex(playerIndex)) return false;

        PlayerStruct p = players[playerIndex];

        // 조건: Ult 600 이상
        if (p.UltimateGauge < 600)
            return false;

        // Ult 600 소모
        p.UltimateGauge -= 600;
        if (p.UltimateGauge < 0) p.UltimateGauge = 0;

        // Guard 전량 소모(=0으로)
        p.GuardGage = 0;

        players[playerIndex] = p;
        return true;
    }
	#endregion
}