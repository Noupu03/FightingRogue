using UnityEngine;

public class GroundChecker : MonoBehaviour//raycast를 이용한 플레이어가 땅인지 아닌지 체크함(프리팹 안에 들어가야함.)
{
    public PlayerManager manager;
    public int playerIndex;

    [Header("Raycast Settings")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float rayDistance = 0.15f;
    [SerializeField] private float rayOffset = 0.25f;

    [Header("Hysteresis")]
    [SerializeField] private float groundedBufferTime = 0.05f;

    private bool lastReportedGrounded;
    private float ungroundedTimer;

    void FixedUpdate()
    {
        if (manager == null) return;

        bool rawGrounded = CheckGrounded();
        bool bufferedGrounded = ApplyHysteresis(rawGrounded);

        //if (bufferedGrounded != lastReportedGrounded)
        //{
            lastReportedGrounded = bufferedGrounded;
            manager.SetGrounded(playerIndex, bufferedGrounded);
        //}
    }

    bool ApplyHysteresis(bool rawGrounded)
    {
        if (rawGrounded)
        {
            ungroundedTimer = 0f;
            return true;
        }

        ungroundedTimer += Time.fixedDeltaTime;

        if (ungroundedTimer < groundedBufferTime)
            return true;

        return false;
    }

    bool CheckGrounded()
    {
        Vector2 origin = transform.position;

        Vector2 left = origin + Vector2.left * rayOffset;
        Vector2 center = origin;
        Vector2 right = origin + Vector2.right * rayOffset;

        bool hitLeft = Physics2D.Raycast(left, Vector2.down, rayDistance, groundMask);
        bool hitCenter = Physics2D.Raycast(center, Vector2.down, rayDistance, groundMask);
        bool hitRight = Physics2D.Raycast(right, Vector2.down, rayDistance, groundMask);

        return hitLeft || hitCenter || hitRight;
    }

    void OnDrawGizmosSelected()
    {
        Vector2 origin = transform.position;

        Vector2 left = origin + Vector2.left * rayOffset;
        Vector2 center = origin;
        Vector2 right = origin + Vector2.right * rayOffset;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(left, left + Vector2.down * rayDistance);
        Gizmos.DrawLine(center, center + Vector2.down * rayDistance);
        Gizmos.DrawLine(right, right + Vector2.down * rayDistance);
    }
}
