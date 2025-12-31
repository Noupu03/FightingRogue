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

    private readonly List<Button> spawnedButtons = new List<Button>();
    private readonly Dictionary<Button, float> lastClickTime = new Dictionary<Button, float>();

    private int ownerIndex;
    private int ownerCost;

    private Action<int, Skill> onBuyRequested;
    private Action onOkRequested;

    private float doubleClickThreshold = 0.28f;

    public void Open(
        int currentRound,
        int loserIndex,
        int cost,
        List<Skill> offers,
        Action<int, Skill> buyRequested,
        Action okRequested
    )
    {
        ownerIndex = loserIndex;
        ownerCost = cost;

        onBuyRequested = buyRequested;
        onOkRequested = okRequested;

        if (shopPanel != null) shopPanel.SetActive(true);
        if (GamePanel != null) GamePanel.SetActive(false);

        if (roundText != null) roundText.text = $"Round {currentRound}";
        RefreshCostUI(cost);

        RefreshOwnerPlayerUI();

        BuildButtons(offers);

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

        // 초기 프리뷰
        if (offers != null && offers.Count > 0) Preview(offers[0]);
        else Preview(null);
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
            lastClickTime[btn] = -999f;

            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = skill != null ? skill.name : "NULL";

            btn.onClick.AddListener(() =>
            {
                HandleClick(btn, skill);
            });
        }
    }

    private void HandleClick(Button btn, Skill skill)
    {
        // 1) 단일 클릭: 프리뷰
        Preview(skill);

        // 2) 더블 클릭: 구매 요청
        float now = Time.unscaledTime;
        float prev = lastClickTime.ContainsKey(btn) ? lastClickTime[btn] : -999f;

        if (now - prev <= doubleClickThreshold)
        {
            onBuyRequested?.Invoke(ownerIndex, skill);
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

}
