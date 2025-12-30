using UnityEngine;
using TMPro;

public struct PlayerData
{
    public PlayerData(int x, int y)
    {
        win = x;
        Hp = y;
    }

    public int win { get; private set; }
    public int Hp { get; set; }
    public void WinPlus() => win++;
}

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        PerkSelecting,
        MatchEnded
    }

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private SkillManager skillManager;

    [Header("Rule")]
    [SerializeField] private int winsToWinMatch = 3;
    [SerializeField] private float roundStartHp = 100f;

    [Header("Round Timer")]
    [SerializeField] private float roundDurationSeconds = 60f; // 라운드 제한 시간(초)
    private float remainTime;

    [Header("UI (TMP)")]
    [SerializeField] private TextMeshProUGUI p1HpText;
    [SerializeField] private TextMeshProUGUI p2HpText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI scoreText;

    private int round;
    private PlayerData Player1 = new PlayerData(0, 0);
    private PlayerData Player2 = new PlayerData(0, 0);

    private GameState state = GameState.Playing;

    private int pendingPerkOwner = -1; // 패배자(퍽 선택자) 0/1, 무승부면 -1

    void Start()
    {
        round = 1;
        StartRound();
        UpdateUIForce();
    }

    void Update()
    {
        if (state != GameState.Playing) return;
        if (playerManager == null) return;

        // ===== 타이머 감소 =====
        remainTime -= Time.deltaTime;
        if (remainTime < 0f) remainTime = 0f;

        float p1Hp = playerManager.GetHp(0);
        float p2Hp = playerManager.GetHp(1);

        UpdateUI(p1Hp, p2Hp, remainTime);

        // ===== 종료 조건 1) HP 0 =====
        if (p1Hp <= 0f || p2Hp <= 0f)
        {
            EndRoundByHp(p1Hp, p2Hp);
            return;
        }

        // ===== 종료 조건 2) 시간 초과 =====
        if (remainTime <= 0f)
        {
            EndRoundByTimeOver(p1Hp, p2Hp);
            return;
        }
    }

    private void StartRound()
    {
        state = GameState.Playing;
        Time.timeScale = 1f;

        remainTime = roundDurationSeconds;

        if (playerManager != null)
        {
            playerManager.SetHp(0, roundStartHp);
            playerManager.SetHp(1, roundStartHp);
        }

        pendingPerkOwner = -1;

        Debug.Log($"Round {round} Start");
    }

    private void EndRoundByHp(float p1Hp, float p2Hp)
    {
        bool p1Dead = p1Hp <= 0f;
        bool p2Dead = p2Hp <= 0f;

        if (p1Dead && p2Dead)
        {
            // HP 동시 0 -> 무승부
            pendingPerkOwner = -1;
            Debug.Log($"Round {round} Draw (Double KO)");
            StartNextRoundImmediate();
            return;
        }

        if (p2Dead)
        {
            // P1 승 / P2 패
            Win(ref Player1);
            pendingPerkOwner = 1;
            Debug.Log($"Round {round} P1 Win (P1 wins={Player1.win})");
        }
        else if (p1Dead)
        {
            // P2 승 / P1 패
            Win(ref Player2);
            pendingPerkOwner = 0;
            Debug.Log($"Round {round} P2 Win (P2 wins={Player2.win})");
        }

        UpdateScoreUI();

        if (CheckMatchEnd()) return;

        EnterPerkSelection(pendingPerkOwner);
    }

    private void EndRoundByTimeOver(float p1Hp, float p2Hp)
    {
        // 시간 초과 시:
        // 1) HP가 같으면 무승부
        // 2) HP가 더 높은 쪽 승리
        // 3) 승리 시 패배자가 퍽 선택(룰 그대로 유지)
        if (Mathf.Approximately(p1Hp, p2Hp))
        {
            pendingPerkOwner = -1;
            Debug.Log($"Round {round} Draw (Time Over)");
            StartNextRoundImmediate();
            return;
        }

        if (p1Hp > p2Hp)
        {
            Win(ref Player1);
            pendingPerkOwner = 1;
            Debug.Log($"Round {round} P1 Win (Time Over) (P1 wins={Player1.win})");
        }
        else
        {
            Win(ref Player2);
            pendingPerkOwner = 0;
            Debug.Log($"Round {round} P2 Win (Time Over) (P2 wins={Player2.win})");
        }

        UpdateScoreUI();

        if (CheckMatchEnd()) return;

        EnterPerkSelection(pendingPerkOwner);
    }

    private void Win(ref PlayerData player)
    {
        player.WinPlus();
    }

    private bool CheckMatchEnd()
    {
        if (Player1.win >= winsToWinMatch)
        {
            DeclareMatchWinner(0);
            return true;
        }

        if (Player2.win >= winsToWinMatch)
        {
            DeclareMatchWinner(1);
            return true;
        }

        return false;
    }

    private void DeclareMatchWinner(int winnerIndex)
    {
        state = GameState.MatchEnded;
        Time.timeScale = 1f;

        Debug.Log(winnerIndex == 0 ? "MATCH WINNER: P1" : "MATCH WINNER: P2");
        // TODO: 최종 승리 UI/연출
    }

    private void EnterPerkSelection(int loserIndex)
    {
        state = GameState.PerkSelecting;

        // 게임 정지 (UI는 클릭 가능)
        Time.timeScale = 0f;

        Debug.Log($"Perk selecting for loser: P{loserIndex + 1}");

        // TODO: 여기서 퍽 선택 UI 패널 켜기 (loserIndex 넘겨서 표시)
    }

    // UI 버튼에서 호출
    public void OnPerkSelected(int loserIndex, string skillName)
    {
        if (state != GameState.PerkSelecting) return;
        if (loserIndex != pendingPerkOwner) return;

        if (skillManager != null && !string.IsNullOrEmpty(skillName))
        {
            //skillManager.giveSkill(skillName);
        }

        // UI 닫기 등 처리 후 라운드 시작
        Time.timeScale = 1f;
        round++;
        StartRound();
        UpdateUIForce();
    }

    private void StartNextRoundImmediate()
    {
        // 무승부는 퍽 선택 없이 바로 다음 라운드
        round++;
        StartRound();
        UpdateUIForce();
    }

    // ===== UI =====

    private void UpdateUI(float p1Hp, float p2Hp, float time)
    {
        if (p1HpText != null) p1HpText.text = Mathf.CeilToInt(p1Hp).ToString();
        if (p2HpText != null) p2HpText.text = Mathf.CeilToInt(p2Hp).ToString();

        if (timeText != null)
        {
            // mm:ss
            int t = Mathf.CeilToInt(time);
            int m = t / 60;
            int s = t % 60;
            timeText.text = $"{m:00}:{s:00}";
        }

        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null) scoreText.text = $"{Player1.win} : {Player2.win}";
    }

    private void UpdateUIForce()
    {
        if (playerManager == null) return;

        float p1Hp = playerManager.GetHp(0);
        float p2Hp = playerManager.GetHp(1);
        UpdateUI(p1Hp, p2Hp, remainTime);
    }
}
