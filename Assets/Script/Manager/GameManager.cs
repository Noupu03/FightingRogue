using UnityEngine;

public struct PlayerData
{
    public PlayerData(int x,int y)
    {
        win = x;
        Hp = y;
    }
    public int win { get; private set; }
    public int Hp { get; set; }
    public void WinPlus() => win++;
}
public class player
{}
public class GameManager : MonoBehaviour
{
    int round;
    private PlayerData Player1 = new PlayerData(0,0);
    private PlayerData Player2 = new PlayerData(0,0);

    private void win(ref PlayerData player)
    {
        player.WinPlus();
    }
}
