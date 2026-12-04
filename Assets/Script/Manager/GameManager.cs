using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 라운드 진행과 승패 판정, 대전 화면의 체력·게이지 표시
public class GameManager : MonoBehaviour
{
    private enum GameState
    {
        Intro,     // ROUND n / FIGHT
        Playing,
        RoundOver, // 라운드 결과 연출
        ShopOpen,
        MatchEnded
    }

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private ShopUIManager shopUI;

    [Header("Shop Rule")]
    [SerializeField] private int loserCostGain = 3;

    [Header("Rule")]
    [SerializeField] private int winsToWinMatch = 3;
    [SerializeField] private float roundStartHp = 1000f;

    [Header("Round Timer")]
    [SerializeField] private float roundDurationSeconds = 60f;

    [Header("UI (TMP)")]
    [SerializeField] private TextMeshProUGUI p1HpText;
    [SerializeField] private TextMeshProUGUI p2HpText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI roundText;

    [Header("UI (UltimateGauge Bar)")]
    [SerializeField] private Slider p1UltimateBar;
    [SerializeField] private Slider p2UltimateBar;

    [Header("UI (Guard Bar)")]
    [SerializeField] private Slider p1GuardGageBar;
    [SerializeField] private Slider p2GuardGageBar;

    [Header("UI (Ultimate Stack)")]
    [SerializeField] private TextMeshProUGUI p1UltStackText;
    [SerializeField] private TextMeshProUGUI p2UltStackText;

    [Header("UI (HP Bar)")]
    [SerializeField] private Slider p1HpBar;
    [SerializeField] private Slider p2HpBar;

    private readonly int[] wins = new int[2];
    private int round = 1;
    private float remainTime;
    private GameState state;
    private MatchMenu matchMenu; // 일시정지와 결과 화면
    private MatchHud hud;        // 라운드 연출과 콤보 표시

    private void Start()
    {
        SetRange(p1UltimateBar, PlayerManager.MaxGauge);
        SetRange(p2UltimateBar, PlayerManager.MaxGauge);
        SetRange(p1GuardGageBar, PlayerManager.MaxGauge);
        SetRange(p2GuardGageBar, PlayerManager.MaxGauge);
        SetRange(p1HpBar, roundStartHp);
        SetRange(p2HpBar, roundStartHp);

        matchMenu = MatchMenu.Create(playerManager);
        hud = MatchHud.Create(playerManager);

        StartRound();
    }

    private void Update()
    {
        if (state == GameState.Playing)
        {
            remainTime = Mathf.Max(0f, remainTime - Time.deltaTime);
        }
        UpdateUI();

        if (state != GameState.Playing) return;

        float p1 = playerManager.GetHp(0);
        float p2 = playerManager.GetHp(1);
        if (p1 <= 0f || p2 <= 0f)
        {
            // 둘이 동시에 쓰러지면 무승부
            EndRound(p1 > 0f ? 0 : p2 > 0f ? 1 : -1, false);
        }
        else if (remainTime <= 0f)
        {
            EndRound(Mathf.Approximately(p1, p2) ? -1 : p1 > p2 ? 0 : 1, true);
        }
    }

    private void StartRound()
    {
        state = GameState.Intro;
        TimeStopManager.Current?.Cancel();
        Time.timeScale = 1f;
        remainTime = roundDurationSeconds;

        playerManager.SetRoundLock(true);
        playerManager.ResetPlayersForNewRound(roundStartHp);
        UpdateUI();

        hud.PlayRoundIntro(round, BeginFight);
    }

    private void BeginFight()
    {
        if (state != GameState.Intro) return;
        state = GameState.Playing;
        playerManager.SetRoundLock(false);
    }

    // winner: 0 = P1, 1 = P2, -1 = 무승부
    private void EndRound(int winner, bool timeOver)
    {
        state = GameState.RoundOver;
        playerManager.SetRoundLock(true);
        if (winner >= 0) wins[winner]++;
        UpdateUI();

        if (winner >= 0 && wins[winner] >= winsToWinMatch)
        {
            state = GameState.MatchEnded;
            hud.Clear();
            matchMenu.ShowResult(winner, wins[0], wins[1]);
            return;
        }

        string title = timeOver ? "TIME OVER" : winner < 0 ? "DOUBLE K.O." : "K.O.";
        hud.PlayRoundEnd(title, winner, () =>
        {
            if (winner < 0) StartNextRound();
            else OpenShop(1 - winner);
        });
    }

    private void OpenShop(int loser)
    {
        state = GameState.ShopOpen;
        hud.Clear();
        playerManager.SetShopLock(true);
        playerManager.AddCost(loser, loserCostGain);
        shopUI.Open(round, loser, OnShopClosed);
    }

    private void OnShopClosed()
    {
        playerManager.SetShopLock(false);
        StartNextRound();
    }

    private void StartNextRound()
    {
        round++;
        StartRound();
    }

    // ===== 화면 표시 =====

    private static void SetRange(Slider bar, float max)
    {
        if (bar == null) return;
        bar.minValue = 0f;
        bar.maxValue = max;
    }

    private void UpdateUI()
    {
        ShowPlayer(0, p1HpText, p1HpBar, p1UltimateBar, p1GuardGageBar, p1UltStackText);
        ShowPlayer(1, p2HpText, p2HpBar, p2UltimateBar, p2GuardGageBar, p2UltStackText);

        if (timeText != null)
        {
            int seconds = Mathf.CeilToInt(remainTime);
            timeText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }
        if (roundText != null) roundText.text = $"Round {round}";
        if (scoreText != null) scoreText.text = $"{wins[0]} : {wins[1]}";
    }

    private void ShowPlayer(int index, TMP_Text hpText, Slider hpBar, Slider ultimateBar, Slider guardBar,
        TMP_Text stackText)
    {
        float hp = playerManager.GetHp(index);
        if (hpText != null) hpText.text = Mathf.CeilToInt(hp).ToString();
        if (hpBar != null) hpBar.value = hp;
        if (ultimateBar != null) ultimateBar.value = playerManager.GetUltimateGauge(index);
        if (guardBar != null) guardBar.value = playerManager.GetGuardGage(index);
        if (stackText != null) stackText.text = playerManager.GetUltimateStack(index).ToString();
    }
}
