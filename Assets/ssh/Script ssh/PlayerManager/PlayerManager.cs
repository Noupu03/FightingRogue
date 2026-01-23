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

	[Header("넉다운 스케일")]
	[SerializeField] private float KnockDownYscale = 0.5f;
	[SerializeField] private float KnockDownXscale = 1f;

	private bool shopLocked = false;

	// 동적 관리 리스트
	private List<PlayerStruct> players = new List<PlayerStruct>();

	[SerializeField] public Skill[] DefaultSkills;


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
		if (shopLocked)
			return;
		// 순회 업데이트(중복 제거)
		for (int i = 0; i < players.Count; i++)
		{
			PlayerStruct p = players[i];   // struct 복사본
			UpdatePlayer(ref p);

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

	#endregion

	#region Player Creation / Index / Sync

	public bool IsValidIndex(int index)//인덱스 맞는지
	{
		return index >= 0 && index < players.Count;
	}

	PlayerStruct CreatePlayer(Vector3 pos, int index, string actionMapName)//플레이어 생성
	{
		GameObject go = Instantiate(playerPrefab, pos, Quaternion.identity);
		//식별용 이름지정
		go.name = $"P{index + 1}";
		GroundChecker checker = go.GetComponent<GroundChecker>();
		checker.manager = this;
		checker.playerIndex = index;

		var map = playerInput.actions.FindActionMap(actionMapName);
		map.Enable();

		// ===== Player Color (P1=Red, P2=Blue) =====
		RendererColorSetManager colorSet = go.GetComponentInChildren<RendererColorSetManager>(true);
		if (colorSet != null)
		{
			// A/B는 알파가 자동으로 1로 고정되고, RGB 최소값도 NormalizeABColor에서 보정됨
			if (index == 0)
			{
				// P1 = 빨간색
				colorSet.A.color = new Color(1f, 0f, 0f, 1f);
				colorSet.B.color = new Color(1f, 0f, 0f, 1f);

				// C는 트레일용(원하면 취향대로)
				colorSet.C.startColor = new Color(1f, 0.2f, 0.2f, 1f);
				colorSet.C.endColor = new Color(1f, 0.2f, 0.2f, 100f / 255f);
			}
			else
			{
				// P2 = 파란색
				colorSet.A.color = new Color(0f, 0f, 1f, 1f);
				colorSet.B.color = new Color(0f, 0f, 1f, 1f);

				// C는 트레일용(원하면 취향대로)
				colorSet.C.startColor = new Color(0.2f, 0.2f, 1f, 1f);
				colorSet.C.endColor = new Color(0.2f, 0.2f, 1f, 100f / 255f);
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

			Hp = 1000f,
			cost = 0,

			UltimateGauge = 0, // 최대 100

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
		: new List<Skill>(DefaultSkills), //기본 스킬 제외 처음엔 비어 있음
		commandOverrides = new Dictionary<Skill, List<InputKey>>(),//커맨드 축소용 오버라이드 딕셔너리

		};

		// 추가: 시작 시에도 기본 스킬 포함해서 정렬
		SortUnlockedSkillsByCommandLength(ref p);

		return p;
	}

	#endregion

	#region Movement / Animation Update

	// ================= Update =================
	void UpdatePlayer(ref PlayerStruct p)//플러이어 갱신.(Update)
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
		p.UltimateGauge = 0;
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

	// ===== KnockDown Params =====
	private const int COMBO_KNOCKDOWN_THRESHOLD = 100;
	private const float KD_HIT_SHOW_TIME = 0f; // "피격(Hit) 출력(1f) 후 즉시 KnockDown"

	// 넉다운 공격(forceKnockDownSkill=true)일 때는 "기존스킬처럼 hit(경직) 재생 후 넉다운"
	public void RequestHit(int playerIndex, int hitStiffness, float hitSlip, float attackerX, bool forceKnockDownSkill, float knockDownXscale, float knockDownYscale)
	{
		if (!IsValidIndex(playerIndex)) return;

		if (hitStiffness < 0) hitStiffness = 0;
		if (hitSlip < 0f) hitSlip = 0f;

		PlayerStruct p = players[playerIndex];

		// 이미 넉다운 중이면 추가 피격 처리 무시(요구사항: 넉다운 모든 클립 동안 HurtBox 사라짐)
		if (p.isKnockDown)
			return;

		// ===== 콤보 누적(조건1) =====
		// "플레이어 경직시마다 comboHitCount가 hit_stiffness만큼 증가"
		p.comboHitCount += hitStiffness;

		// 공격자 방향(플레이어 방향) 계산
		float attackerFacingDir = GetAttackerFacingDir(playerIndex, attackerX);

		// 즉시 저장
		players[playerIndex] = p;
		//Delete Kunbonhun
		//SyncBackToP1P2();

		// ===== 넉다운 조건 판단 =====
		bool knockDownByCombo = (p.comboHitCount > COMBO_KNOCKDOWN_THRESHOLD);
		bool shouldKnockDown = knockDownByCombo || forceKnockDownSkill;

		// 기존 피격 루틴 중단(겹침 방지)
		if (hitRoutineByPlayer[playerIndex] != null)
		{
			StopCoroutine(hitRoutineByPlayer[playerIndex]);
			hitRoutineByPlayer[playerIndex] = null;
		}

		// 넉다운이면 넉다운 루틴 시작
		if (shouldKnockDown)
		{
			// 넉다운 루틴 중복 방지
			if (knockDownRoutineByPlayer[playerIndex] != null)
			{
				StopCoroutine(knockDownRoutineByPlayer[playerIndex]);
				knockDownRoutineByPlayer[playerIndex] = null;
			}

			// 조건1: 누적 넉다운이면 Hit를 1초 보여주고 바로 넉다운
			// 조건2: 넉다운 스킬이면 즉시 넉다운(0초)
			float preHitTime = forceKnockDownSkill ? 0f : KD_HIT_SHOW_TIME;


			knockDownRoutineByPlayer[playerIndex] = StartCoroutine(
			KnockDownRoutine(playerIndex, preHitTime, hitSlip, attackerFacingDir, knockDownXscale, knockDownYscale)
			);


			return;
		}

		// 넉다운 아니면 일반 피격 처리
		hitRoutineByPlayer[playerIndex] = StartCoroutine(
			HitRoutine(playerIndex, hitStiffness, hitSlip, attackerFacingDir)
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
		//Delete Kunbonhun
		//SyncBackToP1P2();

		// 피격 경직 시간 대기(프레임 기준)
		for (int i = 0; i < hitStiffness; i++)
			yield return new WaitForFixedUpdate();

		// 경직 풀리면 comboHitCount =0;(초기화)
		p = players[playerIndex];
		p.comboHitCount = 0;

		// 조작 가능 복귀
		p.isControlAble = true;

		players[playerIndex] = p;

		// NowAttack 복귀는 InputManager에 맡김(EnableControl -> NowAttack 코루틴)
		if (p.transform != null)
		{
			if (p.animator != null) p.animator.SetTrigger("AttackEnded");
			/*InputManager im = p.transform.GetComponent<InputManager>();
            if (im != null)
            {
                im.EnableControl();
            }
            else
            {
                if (p.animator != null) p.animator.SetBool("NowAttack", true);
            }*/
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
		if (hb == null) return;
		if (!IsValidIndex(victimIndex)) return;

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

			// UltimateGauge: 피격, 혹은 공격 적중 시 증가(최대 100)
			AddUltimateGauge(victimIndex, 20);//맞는거
			if (attackerIndex >= 0) AddUltimateGauge(attackerIndex, 30);//때리는거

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

		// UltimateGauge: 피격, 혹은 공격 적중 시 증가(최대 100)
		AddUltimateGauge(victimIndex, 20);//맞는거
		if (attackerIndex >= 0) AddUltimateGauge(attackerIndex, 30);//때리는거

		// 피격 연출 요청(조작불가 통제는 PlayerManager가 전담)
		// 넉다운 스케일도 hitBox에서 가져와서 전달
		RequestHit(
			victimIndex,
			appliedStiffness,
			appliedKnockBack,
			attackerX,
			hb.isKnockDownSkill,
			hb.KnockDownXscale,
			hb.KnockDownYscale
		);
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
		p.UltimateGauge = Mathf.Clamp(value, 0, 100);
		players[playerIndex] = p;
	}

	public void AddUltimateGauge(int playerIndex, int amount)//UltimateGauge add
	{
		if (!IsValidIndex(playerIndex)) return;
		if (amount == 0) return;

		PlayerStruct p = players[playerIndex];
		p.UltimateGauge = Mathf.Clamp(p.UltimateGauge + amount, 0, 100);
		players[playerIndex] = p;
	}
	#endregion

	#region Guard
	public bool IsVictimGuarding(int playerIndex)//가드중인지 를 플레이어한테 돌려줌
	{
		Animator anim = GetAnimatorByIndex(playerIndex);
		if (anim == null) return false;

		AnimatorStateInfo s = anim.GetCurrentAnimatorStateInfo(0);

		return s.IsName("Guard")
			|| s.IsName("Crouch_Guard")
			|| s.IsName("GuardDash");
	}
	// 가드 경직 요청
	public void RequestGuardStiffness(int victimIndex, int guardStiffness)
	{
		if (!IsValidIndex(victimIndex)) return;
		if (guardStiffness < 1) guardStiffness = 1;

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

		// ===== 조작 가능 복귀 =====
		p = players[victimIndex];
		p.isControlAble = true;
		players[victimIndex] = p;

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
	private bool IsDefaultSkillForPlayer(int playerIndex, Skill skill)
	{
		if (skill == null) return true;
		if (DefaultSkills == null) return false;

		for (int i = 0; i < DefaultSkills.Length; i++)
		{
			if (DefaultSkills[i] == skill) return true;
		}
		return false;
	}

	// 플레이어 관점에서 "현재 커맨드"를 가져오기(오버라이드 우선)
	public List<InputKey> GetEffectiveCommand(int playerIndex, Skill skill)
	{
		if (!IsValidIndex(playerIndex)) return null;
		if (skill == null) return null;

		PlayerStruct p = players[playerIndex];

		if (p.commandOverrides != null && p.commandOverrides.TryGetValue(skill, out var overridden))
			return overridden;

		return skill.command;
	}

	// 상점 프리뷰/중복검사 용: 커맨드를 atomic(원소 1개짜리)로 정규화
	private List<InputKey> NormalizeToAtomic(List<InputKey> raw)
	{
		List<InputKey> result = new List<InputKey>();
		if (raw == null) return result;

		for (int i = 0; i < raw.Count; i++)
		{
			AppendAtomic(ref result, raw[i]);
		}
		return result;
	}

	// InputKey 하나에 여러 flag가 있으면 원소 1개짜리로 분해
	// 방향을 먼저, 버튼(공격/기타)을 마지막에 오도록 고정 정렬
	private void AppendAtomic(ref List<InputKey> dst, InputKey k)
	{
		InputState data = k.keyData;

		// 방향(우선)
		AddIfHas(ref dst, data, InputState.Up);
		AddIfHas(ref dst, data, InputState.Down);
		AddIfHas(ref dst, data, InputState.Left);
		AddIfHas(ref dst, data, InputState.Right);

		// 버튼(후순위)
		AddIfHas(ref dst, data, InputState.weekAttack);
		AddIfHas(ref dst, data, InputState.StrongAttack);
		AddIfHas(ref dst, data, InputState.Shield);
		AddIfHas(ref dst, data, InputState.Ultimate);
		AddIfHas(ref dst, data, InputState.Burst);
	}

	private void AddIfHas(ref List<InputKey> list, InputState data, InputState flag)
	{
		if ((data & flag) != 0)
		{
			InputKey one = new InputKey();
			one.keyData = flag;
			list.Add(one);
		}
	}

	// 마지막 트리거(버튼) 판정: 방향키가 아닌 입력이 하나라도 있으면 버튼으로 봄
	private bool IsButtonFlag(InputState f)
	{
		if (f == InputState.weekAttack) return true;
		if (f == InputState.StrongAttack) return true;
		if (f == InputState.Shield) return true;
		if (f == InputState.Ultimate) return true;
		if (f == InputState.Burst) return true;
		return false;
	}

	private int GetStageFromAtomicCount(int atomicCount)
	{
		if (atomicCount == COMMAND_STAGE0_COUNT) return 0;
		if (atomicCount == COMMAND_STAGE1_COUNT) return 1;
		if (atomicCount == COMMAND_STAGE2_COUNT) return 2;
		if (atomicCount == COMMAND_STAGE3_COUNT) return 3;
		return -1;
	}

	// 중복 비교용: atomic 리스트가 완전히 같은지
	private bool AtomicEquals(List<InputKey> a, List<InputKey> b)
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

	// ===== 여기부터 최적화 포인트: "줄이기 가능 여부/결과"를 한 번에 계산 =====

	// 앞에서 2개 제거(최종 결론) 가능한지 검사하고, 가능하면 reducedAtomic을 만들어서 반환
	// 마지막 트리거 커맨드는 못지움(버튼 유지 필수)
	private bool TryBuildReducedAtomic(List<InputKey> currentCommand, out List<InputKey> reducedAtomic)
	{
		reducedAtomic = null;

		List<InputKey> atomic = NormalizeToAtomic(currentCommand);

		// 마지막 원소(버튼)는 삭제 불가라서, atomic.Count <= 1 이면 줄일 수 없음
		if (atomic.Count <= 1) return false;

		// 앞에서 2개 제거(최종 결론)
		if (atomic.Count < 3) return false;

		// 마지막은 버튼이어야 정상 커맨드로 취급
		if (!IsButtonFlag(atomic[atomic.Count - 1].keyData)) return false;

		// 2개 제거
		reducedAtomic = atomic.GetRange(2, atomic.Count - 2);

		if (reducedAtomic.Count < 1) return false;
		if (!IsButtonFlag(reducedAtomic[reducedAtomic.Count - 1].keyData)) return false;

		// 커맨드 길이(0~3단계) 강제
		int stage = GetStageFromAtomicCount(atomic.Count);
		int reducedStage = GetStageFromAtomicCount(reducedAtomic.Count);
		if (stage < 0 || stage > 3) return false;
		if (reducedStage < 0 || reducedStage > 3) return false;

		return true;
	}

	// 특정 플레이어에게서 "줄인 커맨드"가 중복인지 검사
	private bool WouldDuplicateAfterReduce(int playerIndex, Skill targetSkill, List<InputKey> reducedAtomic)
	{
		if (!IsValidIndex(playerIndex)) return true;

		PlayerStruct p = players[playerIndex];
		if (p.unlockedSkills == null) return false;

		for (int i = 0; i < p.unlockedSkills.Count; i++)
		{
			Skill other = p.unlockedSkills[i];
			if (other == null) continue;
			if (other == targetSkill) continue;

			List<InputKey> otherCmd = GetEffectiveCommand(playerIndex, other);
			List<InputKey> otherAtomic = NormalizeToAtomic(otherCmd);

			if (AtomicEquals(otherAtomic, reducedAtomic))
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

			// 기본스킬은 커스텀 불가(최소조건)
			if (IsDefaultSkillForPlayer(playerIndex, s))
				continue;

			// 플레이어 관점 "현재 커맨드"(오버라이드 우선)
			List<InputKey> cmd = GetEffectiveCommand(playerIndex, s);

			// 줄이기 결과 만들기(불가능하면 스킵)
			if (!TryBuildReducedAtomic(cmd, out var reduced))
				continue;

			// 중복 커맨드가 생기면 상점에 등장하지 않음
			if (WouldDuplicateAfterReduce(playerIndex, s, reduced))
				continue;

			result.Add(s);
		}

		return result;
	}

	// 실제 적용: 앞에서 2개 제거한 atomic 커맨드를 오버라이드로 저장
	public bool ApplyReduceCommand(int playerIndex, Skill targetSkill)
	{
		if (!IsValidIndex(playerIndex)) return false;
		if (targetSkill == null) return false;

		// 기본스킬 커스텀 불가
		if (IsDefaultSkillForPlayer(playerIndex, targetSkill))
			return false;

		PlayerStruct p = players[playerIndex];
		if (p.unlockedSkills == null) return false;
		if (!p.unlockedSkills.Contains(targetSkill)) return false; // 언락 안된 스킬은 불가

		// 플레이어 관점 "현재 커맨드"(오버라이드 우선)
		List<InputKey> cmd = GetEffectiveCommand(playerIndex, targetSkill);

		// 줄이기 결과 만들기(불가능하면 실패)
		if (!TryBuildReducedAtomic(cmd, out var reduced))
			return false;

		// 중복이면 적용 불가
		if (WouldDuplicateAfterReduce(playerIndex, targetSkill, reduced))
			return false;

		// 오버라이드 저장(atomic 원소 1개짜리로 유지)
		if (p.commandOverrides == null)
			p.commandOverrides = new Dictionary<Skill, List<InputKey>>();

		p.commandOverrides[targetSkill] = reduced;

		players[playerIndex] = p;

		return true;
	}

	#endregion

}