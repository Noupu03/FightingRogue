using UnityEngine;

//테스트용 스크립트임. 나중에 지울거
public class PlayerHpInspector : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private PlayerManager manager;

    [Header("HP (Runtime)")]
    [SerializeField] private float p1Hp = 100f;
    [SerializeField] private float p2Hp = 100f;

    [Header("Clamp")]
    [SerializeField] private float minHp = 0f;
    [SerializeField] private float maxHp = 100f;

    private void Reset()
    {
        manager = FindObjectOfType<PlayerManager>();
    }

    private void OnValidate()
    {
        // 에디터에서 값 바꿀 때 범위 보정
        p1Hp = Mathf.Clamp(p1Hp, minHp, maxHp);
        p2Hp = Mathf.Clamp(p2Hp, minHp, maxHp);

        // Play 중이면 즉시 반영
        if (Application.isPlaying && manager != null)
        {
            manager.SetHp(0, p1Hp);
            manager.SetHp(1, p2Hp);
        }
    }

    private void Start()
    {
        if (manager == null) return;

        // 시작 시 현재 HP를 인스펙터 값에 동기화
        p1Hp = manager.GetHp(0);
        p2Hp = manager.GetHp(1);
    }

    private void Update()
    {
        if (manager == null) return;

        // 인스펙터에서 바꾼 값이 매 프레임 적용되도록 유지
        manager.SetHp(0, p1Hp);
        manager.SetHp(1, p2Hp);
    }

    // 버튼으로 한 번에 적용하고 싶을 때(선택)
    [ContextMenu("Apply Now")]
    private void ApplyNow()
    {
        if (manager == null) return;

        p1Hp = Mathf.Clamp(p1Hp, minHp, maxHp);
        p2Hp = Mathf.Clamp(p2Hp, minHp, maxHp);

        manager.SetHp(0, p1Hp);
        manager.SetHp(1, p2Hp);
    }

    [ContextMenu("Read From Players")]
    private void ReadFromPlayers()
    {
        if (manager == null) return;

        p1Hp = manager.GetHp(0);
        p2Hp = manager.GetHp(1);
    }
}
