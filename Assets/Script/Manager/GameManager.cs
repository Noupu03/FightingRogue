using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class GameManager : MonoBehaviour//게임 룰들 및 게임 상태 관리
{
    private enum GameState
    {
        Playing,
        ShopOpen,
        MatchEnded
    }

    [Header("Refs")]
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private ShopUIManager shopUI;

    [Header("Shop Rule")]
    [SerializeField] private int loserCostGain = 3;
    [SerializeField] private int offerCount = 6;


    [Header("Rule")]
    [SerializeField] private int winsToWinMatch = 3;
    [SerializeField] private float roundStartHp = 1000f;

    [Header("Round Timer")]
    [SerializeField] private float roundDurationSeconds = 60f;
    private float remainTime;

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

    private int round;
    public int CurrentRound => round;

    private int p1Win;
    private int p2Win;

    private GameState state = GameState.Playing;
    private MatchMenu matchMenu; // pause menu and result screen

    private int shopOwner = -1; // 패자(상점 오픈 대상)

    void Start()
    {
        round = 1;

        // UltimateGauge Bar 초기 세팅
        if (p1UltimateBar != null)
        {
            p1UltimateBar.minValue = 0f;
            p1UltimateBar.maxValue = 1000f;
        }
        if (p2UltimateBar != null)
        {
            p2UltimateBar.minValue = 0f;
            p2UltimateBar.maxValue = 1000f;
        }


        if (p1GuardGageBar != null)
        {
            p1GuardGageBar.minValue = 0f;
            p1GuardGageBar.maxValue = 1000f;
        }
        if (p2GuardGageBar != null)
        {
            p2GuardGageBar.minValue = 0f;
            p2GuardGageBar.maxValue = 1000f;
        }

        // HP Bar 초기 세팅
        if (p1HpBar != null)
        {
            p1HpBar.minValue = 0f;
            p1HpBar.maxValue = roundStartHp;
        }
        if (p2HpBar != null)
        {
            p2HpBar.minValue = 0f;
            p2HpBar.maxValue = roundStartHp;
        }

        if (playerManager != null) matchMenu = MatchMenu.Create(playerManager);

        StartRound();
        UpdateUIForce();
    }

    void Update()
    {
        if (state != GameState.Playing) return;
        if (playerManager == null) return;

        remainTime -= Time.deltaTime;
        if (remainTime < 0f) remainTime = 0f;

        float p1Hp = playerManager.GetHp(0);
        float p2Hp = playerManager.GetHp(1);

        UpdateUI(p1Hp, p2Hp, remainTime);

        if (p1Hp <= 0f || p2Hp <= 0f)
        {
            EndRoundByHp(p1Hp, p2Hp);
            return;
        }

        if (remainTime <= 0f)
        {
            EndRoundByTimeOver(p1Hp, p2Hp);
            return;
        }
    }

    private void StartRound()//라운드 시작
    {
        state = GameState.Playing;
        Time.timeScale = 1f;

        remainTime = roundDurationSeconds;

        if (playerManager != null)
        {
            playerManager.ResetPlayersForNewRound(roundStartHp);

            // 라운드 HP 최대치가 바뀔 수 있으니 Bar maxValue도 갱신
            if (p1HpBar != null) p1HpBar.maxValue = roundStartHp;
            if (p2HpBar != null) p2HpBar.maxValue = roundStartHp;

        }

        shopOwner = -1;
        Debug.Log($"Round {round} Start");
    }

    private void EndRoundByHp(float p1Hp, float p2Hp)//체력줄어서 라운드 끝날때
    {
        bool p1Dead = (p1Hp <= 0f);
        bool p2Dead = (p2Hp <= 0f);

        if (p1Dead && p2Dead)
        {
            StartNextRoundImmediate();
            return;
        }

        if (p2Dead)
        {
            p1Win++;
            shopOwner = 1; // 패자=P2
        }
        else if (p1Dead)
        {
            p2Win++;
            shopOwner = 0; // 패자=P1
        }

        UpdateScoreUI();

        if (CheckMatchEnd()) return;

        OpenShop(shopOwner);
    }

    private void EndRoundByTimeOver(float p1Hp, float p2Hp)//타임오버로 라운드 끝날때
    {
        if (Mathf.Approximately(p1Hp, p2Hp))
        {
            StartNextRoundImmediate();
            return;
        }

        if (p1Hp > p2Hp)
        {
            p1Win++;
            shopOwner = 1;
        }
        else
        {
            p2Win++;
            shopOwner = 0;
        }

        UpdateScoreUI();

        if (CheckMatchEnd()) return;

        OpenShop(shopOwner);
    }

    private void OpenShop(int loserIndex)//상점 열기
    {
        state = GameState.ShopOpen;

        // 플레이어만 상점 잠금
        if (playerManager != null)
        {
            playerManager.SetShopLock(true);
        }

        // 패자 코스트 +3
        playerManager.AddCost(loserIndex, loserCostGain);

        int cost = playerManager.GetCost(loserIndex);

        // 스킬 선택은 ShopUI + SkillManager가 전담
        if (shopUI != null)
        {
            shopUI.Open(round, loserIndex, cost, OnShopOk);
        }
    }

    private void OnBuyRequested(int loserIndex, Skill skill)//buy 요청이 들어왔을때.
    {
        if (state != GameState.ShopOpen) return;
        if (loserIndex != shopOwner) return;
        if (skill == null) return;

        // 코스트 소모
        bool paid = playerManager.TrySpendCost(loserIndex, skill.skillCost);
        if (!paid)
        {
            shopUI.RefreshCostUI(playerManager.GetCost(loserIndex));
            return;
        }

        // 구매=해금
        bool unlocked = playerManager.UnlockSkill(loserIndex, skill);
        if (!unlocked)
        {
            // 이미 해금된 스킬이면 비용 롤백
            playerManager.AddCost(loserIndex, skill.skillCost);
        }

        shopUI.RefreshCostUI(playerManager.GetCost(loserIndex));
    }

    private void OnShopOk()//shop의 ok버튼 누를시
    {
        if (playerManager != null)
        {
            playerManager.SetShopLock(false);
        }
        state = GameState.Playing;

        round++;
        StartRound();
        UpdateUIForce();

    }

    private void StartNextRoundImmediate()//다음라운드 강제 시작
    {
        round++;
        StartRound();
        UpdateUIForce();
    }

    private bool CheckMatchEnd()//매치 끝났을때 체크
    {
        if (p1Win >= winsToWinMatch)
        {
            state = GameState.MatchEnded;
            Debug.Log("MATCH WINNER: P1");
            if (matchMenu != null) matchMenu.ShowResult(0, p1Win, p2Win);
            return true;
        }

        if (p2Win >= winsToWinMatch)
        {
            state = GameState.MatchEnded;
            Debug.Log("MATCH WINNER: P2");
            if (matchMenu != null) matchMenu.ShowResult(1, p1Win, p2Win);
            return true;
        }

        return false;
    }

    // ===== UI =====
    private void UpdateUI(float p1Hp, float p2Hp, float time)//체력, 시간 업데이트.(추후 UI 개선시 수정해야함)
    {
        if (p1HpText != null) p1HpText.text = Mathf.CeilToInt(p1Hp).ToString();
        if (p2HpText != null) p2HpText.text = Mathf.CeilToInt(p2Hp).ToString();

        if (timeText != null)
        {
            int t = Mathf.CeilToInt(time);
            int m = t / 60;
            int s = t % 60;
            timeText.text = $"{m:00}:{s:00}";
        }

        if (roundText != null) roundText.text = $"Round {round}";

        // UltimateGauge Bar 갱신
        if (playerManager != null)
        {
            if (p1UltimateBar != null) p1UltimateBar.value = playerManager.GetUltimateGauge(0);
            if (p2UltimateBar != null) p2UltimateBar.value = playerManager.GetUltimateGauge(1);

            if (p1GuardGageBar != null) p1GuardGageBar.value = playerManager.GetGuardGage(0);
            if (p2GuardGageBar != null) p2GuardGageBar.value = playerManager.GetGuardGage(1);
        }
        // Ultimate Stack(0~5) 갱신
        if (playerManager != null)
        {
            if (p1UltStackText != null) p1UltStackText.text = playerManager.GetUltimateStack(0).ToString();
            if (p2UltStackText != null) p2UltStackText.text = playerManager.GetUltimateStack(1).ToString();
        }

        // HP Bar 갱신
        if (p1HpBar != null) p1HpBar.value = Mathf.Clamp(p1Hp, 0f, p1HpBar.maxValue);
        if (p2HpBar != null) p2HpBar.value = Mathf.Clamp(p2Hp, 0f, p2HpBar.maxValue);

        UpdateScoreUI();
    }

    private void UpdateScoreUI()//점수 UI 업데이트
    {
        if (scoreText != null) scoreText.text = $"{p1Win} : {p2Win}";
    }

    private void UpdateUIForce()//UI 강제전환
    {
        if (playerManager == null) return;

        float p1Hp = playerManager.GetHp(0);
        float p2Hp = playerManager.GetHp(1);
        UpdateUI(p1Hp, p2Hp, remainTime);
    }
}
