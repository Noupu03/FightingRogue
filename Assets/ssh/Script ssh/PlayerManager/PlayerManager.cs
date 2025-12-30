using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
public class PlayerManager : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private PlayerInput playerInput;

    [Header("Skills")]
    [SerializeField] private Skill[] allSkills;//임시

    [SerializeField] private Vector3 p1SpawnPos = new Vector3(-5f, 0f, 0f);
    [SerializeField] private Vector3 p2SpawnPos = new Vector3(5f, 0f, 0f);


    private PlayerStruct p1;
    private PlayerStruct p2;

    // ===== 이동 / 점프 파라미터 =====
    private float moveSpeed = 10f;

    private float jumpStartForce = 20f;
    private float jumpHoldForce = 35f;
    private float maxRiseSpeed = 60f;
    private float riseDamping = 20f;
    private float maxJumpHoldTime = 2f;
    private float fastFallForce = 40f;
    void Start()
    {
        p1 = CreatePlayer(p1SpawnPos, 0, "P1");
        p2 = CreatePlayer(p2SpawnPos, 1, "P2");

    }
    void Update()
    {
        UpdatePlayer(ref p1);
        UpdatePlayer(ref p2);
        // ===== 디버그: P1 / P2 스킬 딕셔너리 상태 =====
        /*
        Debug.Log(
            $"allSkills: {(allSkills == null ? "null" : $"count={allSkills.Length}")}"
        );

        Debug.Log(
            $"[P1] unlockedSkills: {(p1.unlockedSkills == null ? "null" : p1.unlockedSkills.Count.ToString())}"
        );

        Debug.Log(
            $"[P2] unlockedSkills: {(p2.unlockedSkills == null ? "null" : p2.unlockedSkills.Count.ToString())}"
        );*/
    }
    PlayerStruct CreatePlayer(Vector3 pos, int index, string actionMapName)
    {
        GameObject go = Instantiate(playerPrefab, pos, Quaternion.identity);

        GroundChecker checker = go.GetComponent<GroundChecker>();
        checker.manager = this;
        checker.playerIndex = index;

        var map = playerInput.actions.FindActionMap(actionMapName);
        map.Enable();

        Dictionary<SkillKey, Skill> dict = new Dictionary<SkillKey, Skill>();
        if (allSkills != null)
        {
            for (int i = 0; i < allSkills.Length; i++)
            {
                Skill s = allSkills[i];
                if (s == null) continue;

                SkillKey key = s.GetKey();
                if (!dict.ContainsKey(key))
                {
                    dict.Add(key, s);
                }
            }
        }

        return new PlayerStruct//할당
        {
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
            unlockedSkills = dict
        };
    }
    //string a = { $"{up.bool},{down},{},{},{},{},{},{},{}" };

    // ================= Update =================
    void UpdatePlayer(ref PlayerStruct p)
    {
        // ===== 방향 입력 =====
        float x = 0f;
        if (p.left.IsPressed()) x -= 1f;
        if (p.right.IsPressed()) x += 1f;

        p.transform.position += Vector3.right * x * moveSpeed * Time.deltaTime;

        // ===== 수직 입력 =====
        bool upHeld = p.up.IsPressed();
        bool downHeld = p.down.IsPressed();

        bool jumpPressed = p.jump.WasPressedThisFrame();
        bool jumpHeld = p.jump.IsPressed();

        float vertical = 0f;
        if (jumpHeld) vertical = 1f;
        else if (downHeld) vertical = -1f;

        bool jumpStartedThisFrame = HandleJump(ref p, jumpPressed, jumpHeld, vertical);

        // MoveX
        p.animator.SetFloat("MoveX", x);
        p.animator.SetFloat("AbsMoveX", Mathf.Abs(x));//절대값

        // ===== 방향 전환(좌/우 플립) =====
        if (x < -0.01f)
        {
            Vector3 s = p.transform.localScale;
            s.x = -Mathf.Abs(s.x);
            p.transform.localScale = s;
        }
        else if (x > 0.01f)
        {
            Vector3 s = p.transform.localScale;
            s.x = Mathf.Abs(s.x);
            p.transform.localScale = s;
        }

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
    bool HandleJump(ref PlayerStruct p, bool jumpPressed, bool jumpHeld, float verticalInput)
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

    public void SetGrounded(int index, bool grounded)
    {
        if (index == 0) p1.isGrounded = grounded;
        else p2.isGrounded = grounded;
    }

    public bool TryGetSkill(int playerIndex, string state, string input, out Skill skill)
    {
        skill = null;

        SkillKey key = new SkillKey(state, input);
        Dictionary<SkillKey, Skill> dict = null;

        if (playerIndex == 0) dict = p1.unlockedSkills;
        else if (playerIndex == 1) dict = p2.unlockedSkills;

        if (dict == null) return false;

        return dict.TryGetValue(key, out skill);
    }

    public float GetHp(int playerIndex)
    {
        if (playerIndex == 0) return p1.Hp;
        return p2.Hp;
    }

    public void SetHp(int playerIndex, float hp)
    {
        if (playerIndex == 0) p1.Hp = hp;
        else p2.Hp = hp;
    }
    public int GetCost(int playerIndex)
    {
        if (playerIndex == 0) return p1.cost;
        return p2.cost;
    }

    public void AddCost(int playerIndex, int amount)
    {
        if (amount <= 0) return;

        if (playerIndex == 0)
        {
            p1.cost += amount;
        }
        else
        {
            p2.cost += amount;
        }
    }

    public bool TrySpendCost(int playerIndex, int amount)
    {
        if (amount <= 0) return true;

        if (playerIndex == 0)
        {
            if (p1.cost < amount) return false;
            p1.cost -= amount;
            return true;
        }

        if (p2.cost < amount) return false;
        p2.cost -= amount;
        return true;
    }

    // 구매=해금
    public bool UnlockSkill(int playerIndex, Skill skill)
    {
        if (skill == null) return false;

        SkillKey key = skill.GetKey();

        if (playerIndex == 0)
        {
            if (p1.unlockedSkills == null) p1.unlockedSkills = new Dictionary<SkillKey, Skill>();
            if (p1.unlockedSkills.ContainsKey(key)) return false;

            p1.unlockedSkills.Add(key, skill);
            return true;
        }

        if (p1.unlockedSkills == null) p2.unlockedSkills = new Dictionary<SkillKey, Skill>();
        if (p2.unlockedSkills.ContainsKey(key)) return false;

        p2.unlockedSkills.Add(key, skill);
        return true;
    }
    public void ResetPlayersForNewRound(float hpMax)
    {
        ResetOne(ref p1, p1SpawnPos, hpMax);
        ResetOne(ref p2, p2SpawnPos, hpMax);
    }

    private void ResetOne(ref PlayerStruct p, Vector3 spawnPos, float hpMax)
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

}
