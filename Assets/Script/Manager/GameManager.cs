using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public enum GameState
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
    [SerializeField] private int perkPrice = 1; // 일단 고정 가격
    [SerializeField] private Skill[] allSkills; // 오퍼 풀

    [Header("Rule")]
    [SerializeField] private int winsToWinMatch = 3;
    [SerializeField] private float roundStartHp = 100f;

    [Header("Round Timer")]
    [SerializeField] private float roundDurationSeconds = 60f;
    private float remainTime;

    [Header("UI (TMP)")]
    [SerializeField] private TextMeshProUGUI p1HpText;
    [SerializeField] private TextMeshProUGUI p2HpText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI roundText;

    private int round;
    public int CurrentRound => round;

    private int p1Win;
    private int p2Win;

    private GameState state = GameState.Playing;
    private int shopOwner = -1; // 패자(상점 오픈 대상)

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

    private void StartRound()
    {
        state = GameState.Playing;
        Time.timeScale = 1f;

        remainTime = roundDurationSeconds;

        if (playerManager != null)
        {
            playerManager.ResetPlayersForNewRound(roundStartHp);

        }

        shopOwner = -1;
        Debug.Log($"Round {round} Start");
    }

    private void EndRoundByHp(float p1Hp, float p2Hp)
    {
        bool p1Dead = p1Hp <= 0f;
        bool p2Dead = p2Hp <= 0f;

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

    private void EndRoundByTimeOver(float p1Hp, float p2Hp)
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

    private void OpenShop(int loserIndex)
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
        List<Skill> offers = BuildRandomOffers(offerCount);

        if (shopUI != null)
        {
            shopUI.Open(round, loserIndex, cost, OnShopOk);
        }
    }

    private List<Skill> BuildRandomOffers(int count)
    {
        List<Skill> offers = new List<Skill>();
        if (allSkills == null || allSkills.Length == 0) return offers;

        List<int> pool = new List<int>(allSkills.Length);
        for (int i = 0; i < allSkills.Length; i++) pool.Add(i);

        int pick = Mathf.Min(count, pool.Count);
        for (int i = 0; i < pick; i++)
        {
            int r = Random.Range(0, pool.Count);
            int idx = pool[r];
            pool.RemoveAt(r);

            Skill s = allSkills[idx];
            if (s != null) offers.Add(s);
        }

        return offers;
    }

    private void OnBuyRequested(int loserIndex, Skill skill)
    {
        if (state != GameState.ShopOpen) return;
        if (loserIndex != shopOwner) return;
        if (skill == null) return;

        // 코스트 소모
        bool paid = playerManager.TrySpendCost(loserIndex, perkPrice);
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
            playerManager.AddCost(loserIndex, perkPrice);
        }

        shopUI.RefreshCostUI(playerManager.GetCost(loserIndex));
    }

    private void OnShopOk()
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

    private void StartNextRoundImmediate()
    {
        round++;
        StartRound();
        UpdateUIForce();
    }

    private bool CheckMatchEnd()
    {
        if (p1Win >= winsToWinMatch)
        {
            state = GameState.MatchEnded;
            Time.timeScale = 1f;
            Debug.Log("MATCH WINNER: P1");
            return true;
        }

        if (p2Win >= winsToWinMatch)
        {
            state = GameState.MatchEnded;
            Time.timeScale = 1f;
            Debug.Log("MATCH WINNER: P2");
            return true;
        }

        return false;
    }

    // ===== UI =====
    private void UpdateUI(float p1Hp, float p2Hp, float time)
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

        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null) scoreText.text = $"{p1Win} : {p2Win}";
    }

    private void UpdateUIForce()
    {
        if (playerManager == null) return;

        float p1Hp = playerManager.GetHp(0);
        float p2Hp = playerManager.GetHp(1);
        UpdateUI(p1Hp, p2Hp, remainTime);
    }
}
