using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;//디버깅 테스트용

public class PlayerManager : MonoBehaviour//플레이어 이동 및 애니메이션 전반
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private PlayerInput playerInput;

    [SerializeField] private Vector3 p1SpawnPos = new Vector3(-5f, 0f, 0f);
    [SerializeField] private Vector3 p2SpawnPos = new Vector3(5f, 0f, 0f);

    //p1/p2
    private PlayerStruct p1;
    private PlayerStruct p2;

    private bool shopLocked = false;

    // 동적 관리 리스트
    private List<PlayerStruct> players = new List<PlayerStruct>();

    InputManager p1inputManager;
    InputManager p2inputManager;

    //kubonhun added
    [SerializeField] public Skill[] DefaultSkills;

    private Animator animator;


    // ===== 이동 / 점프 파라미터 =====
    [Header("Parameters")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float jumpStartForce = 20f;
    [SerializeField] private float jumpHoldForce = 35f;
    [SerializeField] private float maxRiseSpeed = 60f;
    [SerializeField] private float riseDamping = 20f;
    [SerializeField] private float maxJumpHoldTime = 2f;
    [SerializeField] private float fastFallForce = 30f;

    // 최대 하강 속도(양수로 적고, 내부에서 -로 사용)
    private float maxFallSpeed = 30f;

    void Awake()
    {
        // 생성
        p1 = CreatePlayer(p1SpawnPos, 0, "P1");
        p2 = CreatePlayer(p2SpawnPos, 1, "P2");

        // 리스트로 통합 관리
        players.Clear();
        players.Add(p1);
        players.Add(p2);

        // p1/p2가 외부에서 필요하면 여기서 동기화된 값으로 유지
        SyncBackToP1P2();
    }

    void Update()
    {
        if (shopLocked)
            return;
        // 순회 업데이트(중복 제거)
        for (int i = 0; i < players.Count; i++)
        {
            PlayerStruct p = players[i];   // struct 복사본
            UpdatePlayer(ref p);

            players[i] = p;                // 다시 저장
        }

        // p1/p2 필드도 최신 상태로 유지
        SyncBackToP1P2();

        // ===== 디버그(테스트용): P1 / P2 스킬 리스트 상태 =====
        
        for (int i = 0; i < players.Count; i++)
        {
            var p = players[i];
            string skills = p.unlockedSkills == null
                ? "null"
                : string.Join(", ", p.unlockedSkills.Select(s => s.skillName));

            //Debug.Log($"[P{i}] Cost={p.cost}, Skills=[{skills}]");
        }
        
    }

    private void SyncBackToP1P2()//플레이어 할당
    {
        if (players.Count > 0) p1 = players[0];
        if (players.Count > 1) p2 = players[1];
    }

    public bool IsValidIndex(int index)//인덱스 맞는지
    {
        return index >= 0 && index < players.Count;
    }

    PlayerStruct CreatePlayer(Vector3 pos, int index, string actionMapName)//플레이어 생성
    {
        GameObject go = Instantiate(playerPrefab, pos, Quaternion.identity);
        //식별용 이름지정
        go.name = $"P{index+1}";
        GroundChecker checker = go.GetComponent<GroundChecker>();
        checker.manager = this;
        checker.playerIndex = index;

        var map = playerInput.actions.FindActionMap(actionMapName);
        map.Enable();

        return new PlayerStruct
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

            Hp = 100f,
            cost = 0,

            isGrounded = false,
            isJumping = false,
            isControlAble = false,
            animElapsedTime = 0f,
            jumpTimer = 0f,
            wasGrounded = false,


            unlockedSkills = (DefaultSkills == null)
                ? new List<Skill>()
                : new List<Skill>(DefaultSkills) //기본 스킬 제외 처음엔 비어 있음
        };
    }

    // ================= Update =================
    void UpdatePlayer(ref PlayerStruct p)//플러이어 갱신.(Update)
    {
        float xInput = 0f;
        if (p.animator.GetBool("IsAttack")|(!p.isJumping))//공격중 정지용, 점프 중에는 정지 해제
        {
            // IsControl(현재 구조에서 조작 가능 여부 애니 파라미터)
            p.animator.SetBool("IsControl", p.isControlAble);

            // 조작 불가면 입력 기반 이동/점프는 막고, 애니 파라미터만 정리
            if (!p.isControlAble)
            {
                p.animator.SetFloat("MoveX", 0f);
                p.animator.SetFloat("AbsMoveX", 0f);
                p.animator.SetBool("IsCrouch", false);
                p.animator.SetBool("IsGrounded", p.isGrounded);
                return;
            }


            // ===== 입력(좌/우) =====
            // 입력값은 '바라보는 방향' 전환에도 사용해야 하므로 따로 보관
            if (p.left.IsPressed()) xInput -= 1f;
            if (p.right.IsPressed()) xInput += 1f;

            // ===== 수직 입력 =====
            bool upHeld = p.up.IsPressed();
            bool downHeld = p.down.IsPressed();

            bool jumpPressed = p.jump.WasPressedThisFrame();
            bool jumpHeld = p.jump.IsPressed();

            // ===== Crouch(앉기) =====
            // 조건: isControlAble==true 이면서, 지상에서, 아래키 홀드 중일 때만 진입/유지
            // 점프/공격은 가능해야 하므로 입력은 막지 않고, 이동만 막는다
            bool isCrouching = p.isControlAble && p.isGrounded && downHeld;
            p.animator.SetBool("IsCrouch", isCrouching);

            // ===== 이동 적용 =====
            // 앉은 상태에서는 좌우 이동만 막힘(점프/공격 입력은 그대로)
            float xMove = isCrouching ? 0f : xInput;

            // 현재 코드는 Transform 이동을 사용
            p.transform.position += Vector3.right * xMove * moveSpeed * Time.deltaTime;

            

            // ===== 점프 처리 =====
            // 앉은 상태에서도 점프 가능해야 하므로 그대로 처리
            float vertical = 0f;
            if (jumpHeld) vertical = 1f;
            else if (downHeld) vertical = -0.5f;//하강속도

            bool jumpStartedThisFrame = HandleJump(ref p, jumpPressed, jumpHeld, vertical);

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

            // Jump 상태 플래그(애니용): 공중이면 true로 두는 편이 안정적
            // (Jump/OnAir/Land 트랜지션 구성에 따라 필요 없으면 제거 가능)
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
            }
            p.wasGrounded = p.isGrounded;
        }
        // 앉은 상태에서 "바라보는 방향"은 바뀌어야 함
        // 이동은 막았더라도 입력(xInput)이 있으면 플립은 수행
        //공격중 플립을 막기 위해 루프에서 뺴둠
        if (p.animator.GetBool("IsGrounded")&&(p.animator.GetBool("IsAttack")))//플립(땅일때, 공격중일때)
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

    bool HandleJump(ref PlayerStruct p, bool jumpPressed, bool jumpHeld, float verticalInput)//점프 통제
    {
        bool started = false;

        bool jump = verticalInput > 0;
        bool down = verticalInput < 0;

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

        if (!p.isGrounded && down)
        {
            p.rb.linearVelocity = new Vector2(p.rb.linearVelocity.x, -fastFallForce);
        }


        // 버튼을 떼면 홀드 점프 종료
        if (!jumpHeld)
        {
            p.isJumping = false;
        }

        return started;
    }

    public void SetGrounded(int index, bool grounded)//grounded 초기화
    {
        if (!IsValidIndex(index)) return;

        PlayerStruct p = players[index];
        p.isGrounded = grounded;
        players[index] = p;

        // p1/p2도 최신화
        SyncBackToP1P2();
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

        SyncBackToP1P2();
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

        SyncBackToP1P2();
    }

    public bool TrySpendCost(int playerIndex, int amount)//코스트 소비
    {
        if (amount <= 0) return true;
        if (!IsValidIndex(playerIndex)) return false;

        PlayerStruct p = players[playerIndex];
        if (p.cost < amount) return false;

        p.cost -= amount;
        players[playerIndex] = p;

        SyncBackToP1P2();
        return true;
    }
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

        SyncBackToP1P2();
        return true;
    }

    public void ResetPlayersForNewRound(float hpMax)//새라운드시 플레이어 초기화
    {
        // 기존 p1SpawnPos/p2SpawnPos 유지하면서도, 리스트로 처리
        for (int i = 0; i < players.Count; i++)
        {
            Vector3 spawnPos = Vector3.zero;

            if (i == 0) spawnPos = p1SpawnPos;
            else if (i == 1) spawnPos = p2SpawnPos;

            PlayerStruct p = players[i];
            ResetOne(ref p, spawnPos, hpMax);
            players[i] = p;
        }
        SyncBackToP1P2();
    }

    private void ResetOne(ref PlayerStruct p, Vector3 spawnPos, float hpMax)//새라운드시 초기화할것들
    {
        if (p.transform != null)
        {
            p.transform.position = spawnPos;
        }

        if (p.rb != null)
        {
            p.rb.linearVelocity = Vector2.zero;
            p.rb.angularVelocity = 0f;
        }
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

    //kubonhun Added
    public PlayerStruct? GetPlayerStruct(string PlayerName)
    {
        Debug.Log($"PlayerStruct실행되었나?{PlayerName}, Players의 길이{players.Count()}");
        for (int i = 0; IsValidIndex(i);i++)
        {
            Debug.Log(players[i].name);
        }
        return players.Find(p => p.name == PlayerName);
    }
    public InputActionMap GetPlayerActionmap(string name)
    {
        return playerInput.actions.FindActionMap(name);
    }
    public void SetShopLock(bool locked)//상점열때 플레이어 정지하기 
    {
        shopLocked = locked;

        // 상점 락이면 입력 매니저도 같이 잠금(참조 누락 방지)
        InputManager[] ims = FindObjectsByType<InputManager>(FindObjectsSortMode.None);
        for (int i = 0; i < ims.Length; i++)
        {
            ims[i].SetInputLock(locked);
        }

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
            SyncBackToP1P2();
        }
    }

    // 상점/UI에서 플레이어의 해금 스킬 목록을 읽기 위한 용도
    public List<Skill> GetUnlockedSkills(int playerIndex)
    {
        if (!IsValidIndex(playerIndex)) return null;

        // struct 복사
        PlayerStruct p = players[playerIndex];

        return p.unlockedSkills;
    }

    // ===== Hit Control + Knockback  =====
    private Coroutine[] hitRoutineByPlayer = new Coroutine[2];//중복적용 막기

    public void RequestHit(int playerIndex, int hitStiffness, float hitSlip, float attackerX)//히트 요청.
    {
        if (!IsValidIndex(playerIndex)) return;

        if (hitStiffness < 0) hitStiffness = 0;

        // 넉백은 음수로 들어오면 0 처리
        if (hitSlip < 0f) hitSlip = 0f;

        // 기존 피격 루틴 중단(겹침 방지)
        if (hitRoutineByPlayer[playerIndex] != null)
        {
            StopCoroutine(hitRoutineByPlayer[playerIndex]);
            hitRoutineByPlayer[playerIndex] = null;
        }
        hitRoutineByPlayer[playerIndex] = StartCoroutine(HitRoutine(playerIndex, hitStiffness, hitSlip, attackerX));
    }

    private System.Collections.IEnumerator HitRoutine(int playerIndex, int hitStiffness, float hitSlip, float attackerX)//히트시 적용되는 루틴들(코루틴 사용함)
    {
        PlayerStruct p = players[playerIndex];

        // 조작 불가
        p.isControlAble = false;

        // Hit 애니메이션 강제 재생(상태전이 X)
        if (p.animator != null)
        {
            p.animator.SetBool("IsAttack", false);
            p.animator.CrossFade("Hit", 0f);
        }

        // 공격자 방향(플레이어 방향) 계산
        float attackerFacingDir = GetAttackerFacingDir(playerIndex, attackerX);

        // 넉백 적용(1회)
        ApplyHitSlip(ref p, hitSlip, attackerFacingDir);

        players[playerIndex] = p;
        SyncBackToP1P2();

        // 피격 경직 시간 대기(프레임 기준)
        for (int i = 0; i < hitStiffness; i++)
            yield return new WaitForFixedUpdate();

        // 조작 가능 복귀
        p = players[playerIndex];
        p.isControlAble = true;

        players[playerIndex] = p;
        SyncBackToP1P2();

        // IsAttack 복귀는 InputManager에 맡김(EnableControl -> IsAttack 코루틴)
        if (p.transform != null)
        {
            InputManager im = p.transform.GetComponent<InputManager>();
            if (im != null)
            {
                im.EnableControl();
            }
            else
            {
                if (p.animator != null) p.animator.SetBool("IsAttack", true);
            }
        }

        hitRoutineByPlayer[playerIndex] = null;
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

}