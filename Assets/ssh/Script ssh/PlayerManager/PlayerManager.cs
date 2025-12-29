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
        p1 = CreatePlayer(new Vector3(-5, 0), 0, "P1");
        p2 = CreatePlayer(new Vector3(5, 0), 1, "P2");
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

            isGrounded = false,
            isJumping = false,
            isControlAble = false,
            animElapsedTime = 0f,
            jumpTimer = 0f,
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
        bool jumpHeld = p.jump.IsPressed();

        float vertical = 0f;
        if (jumpHeld) vertical = 1f;
        else if (downHeld) vertical = -1f;

        HandleJump(ref p, vertical);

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

        // Jump trigger: 지상에서만
        if (p.isGrounded && p.jump.WasPressedThisFrame())
        {
            p.animator.SetTrigger("Jump");
            p.animator.SetBool("IsJumping", true);
        }

        // Jump 상태가 아니면 IsJumping 해제
        // (Jump 애니가 끝나서 OnAir로 넘어간 시점)
        AnimatorStateInfo state = p.animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("Jump"))
        {
            p.animator.SetBool("IsJumping", false);
        }


    }



    void HandleJump(ref PlayerStruct p, float verticalInput)
    {
        bool jump = verticalInput > 0;
        bool down = verticalInput < 0;

        if (jump && p.isGrounded && !p.isJumping)
        {
            p.isJumping = true;
            
            p.jumpTimer = 0f;

            p.rb.linearVelocity = new Vector2(p.rb.linearVelocity.x, jumpStartForce);
        }

        if (jump && p.isJumping)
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

        if (!jump)
        {
            p.isJumping = false;
        }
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

}
