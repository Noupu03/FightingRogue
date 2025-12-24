using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private float moveSpeed = 10f;

    private float jumpStartForce = 20f;   // 처음 튀는 힘
    private float jumpHoldForce = 35f;     // 홀딩 중 보정 힘
    private float maxRiseSpeed = 60f;     // 상승 속도 상한
    private float riseDamping = 20f;     // 상승 감속 계수

    private float maxJumpHoldTime = 2f; //최대 홀딩타임

    private float fastFallForce = 40f;  //down키 입력시 떨어지는 속도

    private Rigidbody2D rb;
    private PlayerInputScript input;

    private bool isGrounded = false;    //땅인지 체크
    private bool isJumping = false;     //점프중인지 체크
    private float jumpTimer = 0f;

    void Awake()
    {
        input = GetComponent<PlayerInputScript>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        Vector3 dir = Vector3.zero;

        if (input.Left) dir.x -= 1f;
        if (input.Right) dir.x += 1f;

        // 빠른 낙하
        if (!isGrounded && input.Down)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -fastFallForce);
        }

        if (input.Up)
        {
            Debug.Log($"{gameObject.name} Up Pressed");
        }
        dir.Normalize();
        transform.position += dir * moveSpeed * Time.deltaTime;

        HandleJump();
    }
    void HandleJump()
    {
        // 점프 시작 (강하게 튐)
        if (input.Jump && isGrounded && !isJumping)
        {
            isJumping = true;
            isGrounded = false;
            jumpTimer = 0f;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpStartForce);
        }

        // 점프 홀딩
        if (input.Jump && isJumping)
        {
            jumpTimer += Time.deltaTime;

            if (jumpTimer < maxJumpHoldTime)
            {
                float t = jumpTimer / maxJumpHoldTime;
                float currentForce = Mathf.Lerp(jumpHoldForce, 0f, t);

                float newY = rb.linearVelocity.y + currentForce * Time.deltaTime;

                // 상승 속도 제한
                newY = Mathf.Min(newY, maxRiseSpeed);

                rb.linearVelocity = new Vector2(rb.linearVelocity.x, newY);
            }
            else
            {
                isJumping = false;
            }
        }

        // 상승 중 감속 
        if (rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                Mathf.MoveTowards(
                    rb.linearVelocity.y,
                    0f,
                    riseDamping * Time.deltaTime
                )
            );
        }

        if (!input.Jump)
        {
            isJumping = false;
        }
    }
    
    // 바닥 판정
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
            isJumping = false;
            jumpTimer = 0f;
        }
    }
}
