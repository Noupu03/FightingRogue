using UnityEngine;

public class hitBox : MonoBehaviour
{

    private BoxCollider2D boxCollider;
    //아래 4개 건들면 안됨
    public int Damage;
    public int guard_Damage;
    public int guard_stiffness;
    public int hit_stiffness;
    //위에 4개 건들면 안됨
    
    void OnEnable()
    {
        boxCollider = GetComponent<BoxCollider2D>();
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"{other.name}충돌감지");
        if(other.name=="P2")
        {
            PlayerManager playerManager = FindAnyObjectByType<PlayerManager>().GetComponent<PlayerManager>();
            playerManager.SetHp(1, playerManager.GetHp(1) - Damage);
            Debug.Log($"체력은 {playerManager.GetHp(1)}");
            Debug.Log($"{other.name} + 가  + {Damage} + 의 데미지를 입었습니다");
        }
    }
}