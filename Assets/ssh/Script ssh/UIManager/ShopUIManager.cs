using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopUIManager : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject GamePanel;

    [Header("Right Perk List")]
    [SerializeField] private Transform perkButtonParent;
    [SerializeField] private Button perkButtonPrefab;

    [Header("Left Preview")]
    [SerializeField] private TextMeshProUGUI previewNameText;
    [SerializeField] private Animator previewAnimator;
    [SerializeField] private string previewTriggerName = "Preview";

    [Header("Top UI")]
    [SerializeField] private TextMeshProUGUI roundText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI ownerPlayerText;

    [Header("Bottom")]
    [SerializeField] private Button okButton;

    [Header("Refs")]
    [SerializeField] private SkillManager skillManager;


    private readonly List<Button> spawnedButtons = new List<Button>();
    private readonly Dictionary<Button, float> lastClickTime = new Dictionary<Button, float>();

    private int ownerIndex;
    private int ownerCost;

    private Action onOkRequested;

    private float doubleClickThreshold = 0.28f;

    public void Open(
    int currentRound,
    int loserIndex,
    int cost,
    Action okRequested
    )



    {
        ownerIndex = loserIndex;
        ownerCost = cost;

        onOkRequested = okRequested;

        if (shopPanel != null) shopPanel.SetActive(true);
        if (GamePanel != null) GamePanel.SetActive(false);

        if (roundText != null) roundText.text = $"Round {currentRound}";
        RefreshCostUI(cost);

        RefreshOwnerPlayerUI();

        List<Skill> all = null;
        if (skillManager != null)
        {
            all = skillManager.GetAllSkills(); // 전체 받아오기
        }
        List<Skill> offers = PickRandomOffersFromAll(all, 6);

        BuildButtons(offers);

        // 초기 프리뷰
        if (offers != null && offers.Count > 0) Preview(offers[0]);
        else Preview(null);



        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(() =>
            {
                if (shopPanel != null) shopPanel.SetActive(false);
                if (GamePanel != null) GamePanel.SetActive(true);
                onOkRequested?.Invoke();
            });
        }

    }

    public void RefreshCostUI(int newCost)
    {
        ownerCost = newCost;
        if (costText != null) costText.text = ownerCost.ToString();
    }

    private void BuildButtons(List<Skill> offers)
    {
        ClearButtons();

        if (perkButtonPrefab == null || perkButtonParent == null) return;
        if (offers == null) return;

        for (int i = 0; i < offers.Count; i++)
        {
            Skill skill = offers[i];

            Button btn = Instantiate(perkButtonPrefab, perkButtonParent);
            spawnedButtons.Add(btn);
            lastClickTime[btn] = -999f;//-999f 는 “이 버튼은 지금 더블클릭 판정에서 제외하라” 라는 의미의 의도적인 더미 타임값

            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = skill != null ? skill.name : "NULL";

            btn.onClick.AddListener(() =>
            {
                SkillChoice(btn, skill);
            });
        }
    }

    private void SkillChoice(Button btn, Skill skill)//플머 주저리에 있는 skillChoice 함수
    {
        // 1) 단일 클릭: 프리뷰
        Preview(skill);

        // 2) 더블 클릭: 구매 요청
        float now = Time.unscaledTime;
        float prev = lastClickTime.ContainsKey(btn) ? lastClickTime[btn] : -999f;

        if (now - prev <= doubleClickThreshold)
        {
            int needCost = (skill != null) ? skill.skillCost : 0;

            // 코스트 부족이면 구매 불가
            if (ownerCost < needCost)
            {
                lastClickTime[btn] = -999f;
                return;
            }

            // 구매 처리
            if (skillManager != null)
            {
                skillManager.TryBuySkill(ownerIndex, skill);

                // ShopUI가 코스트를 직접 관리하는 구조라면 여기서 차감
                ownerCost -= needCost;
                RefreshCostUI(ownerCost);

                // 만약 SkillManager가 코스트를 내부에서 관리한다면, 아래 한 줄로 대체하세요.
                // RefreshCostUI(skillManager != null ? skillManager.GetCost(ownerIndex) : ownerCost);
            }
            else
            {
                // SkillManager가 없으면 UI만 차감 처리
                ownerCost -= needCost;
                RefreshCostUI(ownerCost);
            }

            lastClickTime[btn] = -999f;
            return;
        }

        lastClickTime[btn] = now;
    }

    private void Preview(Skill skill)
    {
        if (previewNameText != null)
        {
            previewNameText.text = skill != null ? skill.name : "";
        }

        if (previewAnimator != null && !string.IsNullOrEmpty(previewTriggerName))
        {
            previewAnimator.ResetTrigger(previewTriggerName);
            previewAnimator.SetTrigger(previewTriggerName);
        }
    }

    private void ClearButtons()
    {
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null)
            {
                Destroy(spawnedButtons[i].gameObject);
            }
        }
        spawnedButtons.Clear();
        lastClickTime.Clear();
    }

    private void RefreshOwnerPlayerUI()
    {
        if (ownerPlayerText == null) return;

        // 예: ownerIndex = 0 -> Player 1
        ownerPlayerText.text = $"Player {ownerIndex + 1} Selecting";
    }

    private List<Skill> PickRandomOffersFromAll(List<Skill> all, int count)
    {
        List<Skill> result = new List<Skill>();
        if (all == null || all.Count == 0) return result;

        // null 제거 + 풀 생성
        List<Skill> pool = new List<Skill>();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null) pool.Add(all[i]);
        }

        int pick = Mathf.Min(count, pool.Count);
        for (int i = 0; i < pick; i++)
        {
            int r = UnityEngine.Random.Range(0, pool.Count);
            result.Add(pool[r]);
            pool.RemoveAt(r); // 중복 방지
        }

        return result;
    }


}
