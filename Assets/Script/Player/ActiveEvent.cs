using UnityEngine;

public class ActiveEvent : MonoBehaviour
{
    // 필살기 클립의 애니메이션 이벤트에서 호출한다.
    public void ActiveTimeStop(int Damage)
    {
        TimeStopManager.Current?.StartHitStop(Damage);
    }
}
