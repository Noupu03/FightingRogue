using UnityEngine;

// 이동, 점프, 벽 점프
public partial class PlayerManager
{
    [Header("이동")]
    [SerializeField] private float MaxMoveSpeed = 10f;
    [SerializeField] private float moveAccel = 80f;
    [SerializeField] private float moveDecel = 100f;
    [SerializeField] private float minStartSpeed = 5f; // 땅에서 출발하는 순간의 최소 속도

    [Header("점프")]
    [SerializeField] private float jumpStartForce = 20f;
    [SerializeField] private float jumpHoldForce = 35f;
    [SerializeField] private float maxRiseSpeed = 60f;
    [SerializeField] private float riseDamping = 20f;
    [SerializeField] private float maxJumpHoldTime = 2f;

    [Header("벽 점프")]
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private float wallCheckDistance = 0.25f;
    [SerializeField] private Vector2 wallCheckOffset = new Vector2(0.15f, 0.9f);
    [SerializeField] private float wallTokenRechargeLockSeconds = 0.15f;
    [SerializeField] private float wallJumpBoostDuration = 2f;
    [SerializeField] private AnimationCurve wallJumpBoostCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
    [SerializeField] private float wallJumpBoostX = 18f; // 시간이 지나며 0 으로 줄어드는 수평 속도
    [SerializeField] private float wallJumpBoostY = 22f;

    private void UpdateMovement(PlayerState player)
    {
        Animator animator = player.animator;
        bool listening = !roundLocked;
        bool canControl = player.CanControl;

        bool downHeld = listening && player.down.IsPressed();
        bool crouching = canControl && player.isGrounded && downHeld;
        animator.SetBool("IsCrouch", crouching);

        float xInput = 0f;

        // 땅에서 공격하는 동안은 움직이지 않는다.
        if (!animator.GetBool("NowAttack") || !animator.GetBool("IsGrounded"))
        {
            animator.SetBool("IsControl", canControl);

            // 조작 불가: 속도는 넉백에 맡기고 애니메이터 값만 정리한다.
            if (!canControl)
            {
                animator.SetFloat("MoveX", 0f);
                animator.SetFloat("AbsMoveX", 0f);
                animator.SetBool("IsGrounded", player.isGrounded);
                return;
            }

            if (listening && player.left.IsPressed()) xInput -= 1f;
            if (listening && player.right.IsPressed()) xInput += 1f;

            float xMove = crouching ? 0f : xInput;
            ApplyHorizontalVelocity(player, xMove);

            UpdateWall(player);

            bool jumpStarted = HandleJump(player,
                listening && player.jump.WasPressedThisFrame(),
                listening && player.jump.IsPressed());

            animator.SetFloat("MoveX", xMove);
            animator.SetFloat("AbsMoveX", Mathf.Abs(xMove));
            animator.SetBool("IsGrounded", player.isGrounded);

            if (jumpStarted)
            {
                animator.ResetTrigger("Jump");
                animator.SetTrigger("Jump");
            }
            animator.SetBool("IsJumping", !player.isGrounded);

            if (!player.wasGrounded && player.isGrounded)
            {
                animator.ResetTrigger("Jump");
                player.isJumping = false;
                player.wallJumpToken = false;
                player.wallDirection = 0;
            }
            player.wasGrounded = player.isGrounded;
        }

        // 앉아서 못 움직이더라도 방향은 바꿀 수 있다. 공격 중에는 바꾸지 않는다.
        if (animator.GetBool("IsGrounded") && !animator.GetBool("NowAttack"))
        {
            player.Face(xInput);
        }
    }

    private void ApplyHorizontalVelocity(PlayerState player, float xMove)
    {
        bool boosting = player.wallBoostTimer > 0f;
        if (boosting) xMove *= 0.5f; // 벽 점프 중에는 입력의 영향을 줄인다.

        float target = xMove * MaxMoveSpeed;
        if (boosting)
        {
            float progress = 1f - Mathf.Clamp01(player.wallBoostTimer / Mathf.Max(0.01f, wallJumpBoostDuration));
            target += player.wallBoostX * wallJumpBoostCurve.Evaluate(progress);
            player.wallBoostTimer = Mathf.Max(0f, player.wallBoostTimer - Time.deltaTime);
        }

        float current = player.rb.linearVelocity.x;
        if (player.isGrounded && Mathf.Abs(xMove) > 0.01f && Mathf.Abs(current) < 0.01f)
        {
            current = Mathf.Sign(xMove) * minStartSpeed;
        }

        float rate = Mathf.Abs(target) > 0.01f ? moveAccel : moveDecel;
        float next = Mathf.MoveTowards(current, target, rate * Time.deltaTime);
        player.rb.linearVelocity = new Vector2(next, player.rb.linearVelocity.y);
    }

    // 점프가 이번 프레임에 시작됐으면 true
    private bool HandleJump(PlayerState player, bool pressed, bool held)
    {
        Rigidbody2D rb = player.rb;

        if (pressed && !player.isGrounded && player.wallJumpToken && player.wallDirection != 0)
        {
            WallJump(player);
            return true;
        }

        bool started = false;
        if (pressed && player.isGrounded && !player.isJumping)
        {
            player.isJumping = true;
            player.jumpTimer = 0f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpStartForce);
            started = true;
        }

        // 누르고 있는 동안 더 올라간다.
        if (held && player.isJumping)
        {
            player.jumpTimer += Time.deltaTime;
            if (player.jumpTimer < maxJumpHoldTime)
            {
                float force = Mathf.Lerp(jumpHoldForce, 0f, player.jumpTimer / maxJumpHoldTime);
                float rise = Mathf.Min(rb.linearVelocity.y + force * Time.deltaTime, maxRiseSpeed);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rise);
            }
            else
            {
                player.isJumping = false;
            }
        }

        if (rb.linearVelocity.y > 0f)
        {
            float damped = Mathf.MoveTowards(rb.linearVelocity.y, 0f, riseDamping * Time.deltaTime);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, damped);
        }

        if (!held) player.isJumping = false;
        return started;
    }

    private void WallJump(PlayerState player)
    {
        float away = -player.wallDirection;

        player.isJumping = false;
        player.jumpTimer = maxJumpHoldTime;
        player.wallBoostX = away * wallJumpBoostX;
        player.wallBoostTimer = wallJumpBoostDuration;

        Vector2 velocity = player.rb.linearVelocity;
        velocity.y = Mathf.Max(velocity.y, wallJumpBoostY);
        player.rb.linearVelocity = velocity;

        player.wallJumpToken = false;
        player.wallTokenLock = wallTokenRechargeLockSeconds;
        player.Face(away);
    }

    private void UpdateWall(PlayerState player)
    {
        player.wallTokenLock = Mathf.Max(0f, player.wallTokenLock - Time.deltaTime);

        player.wallDirection = 0;
        if (!player.isGrounded)
        {
            Vector2 origin = (Vector2)player.transform.position + wallCheckOffset;
            if (Physics2D.Raycast(origin, Vector2.left, wallCheckDistance, wallMask)) player.wallDirection = -1;
            else if (Physics2D.Raycast(origin, Vector2.right, wallCheckDistance, wallMask)) player.wallDirection = 1;
        }

        player.wallJumpToken = player.wallDirection != 0 && player.wallTokenLock <= 0f;
    }
}
