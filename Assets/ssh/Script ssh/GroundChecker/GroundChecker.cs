using UnityEngine;

public class GroundChecker : MonoBehaviour
{
    public PlayerManager manager;
    public int playerIndex;

    void OnCollisionEnter2D(Collision2D col)
    {
        if (manager == null) return;
        if (!col.gameObject.CompareTag("Ground")) return;

        manager.SetGrounded(playerIndex, true);
    }
}
