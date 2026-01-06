using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Playables;//상점 미리보기 전용
using UnityEngine.Animations;//상점 미리보기 전용

public class ShopUIManager : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject GamePanel;

    [Header("Right Perk List")]
    [SerializeField] private Transform perkButtonParent;
    [SerializeField] private Button perkButtonPrefab;

    [Header("Left Preview Prefab Root")]
    [SerializeField] private GameObject previewRoot;

    [Header("Left Preview Texts")]
    [SerializeField] private TextMeshProUGUI previewNameText;
    [SerializeField] private TextMeshProUGUI previewCommandText;
    [SerializeField] private TextMeshProUGUI previewCostText;

    [Header("Left Preview UI Animation")]
    [SerializeField] private Animator previewAnimator;
    [SerializeField] private string previewTriggerName = "Preview";

    [Header("Preview Stickman")]
    [SerializeField] private Animator stickmanAnimator;

    [Header("Stickman Preview Clip")]
    [SerializeField] private string previewBaseClipName = "Preview_Default";

    [Header("Top UI")]
    [SerializeField] private TextMeshProUGUI roundText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI ownerPlayerText;

    [Header("Bottom")]
    [SerializeField] private Button okButton;

    [Header("Refs")]
    [SerializeField] private SkillManager skillManager;

    private PlayableGraph previewGraph;//상점 미리보기 전용
    private AnimationPlayableOutput previewOutput;//상점 미리보기 전용
    private AnimationClipPlayable previewClipPlayable;//상점 미리보기 전용

    private readonly List<Button> spawnedButtons = new List<Button>();
    private readonly Dictionary<Button, float> lastClickTime = new Dictionary<Button, float>();

    private int ownerIndex;
    private int ownerCost;

    private Action onOkRequested;
    private float doubleClickThreshold = 0.28f;

    // ===== Stickman Override =====
    private AnimatorOverrideController stickmanAoc;
    private RuntimeAnimatorController stickmanBaseController;

    // ================= Open =================
    public void Open(int currentRound, int loserIndex, int cost, Action okRequested)
    {
        ownerIndex = loserIndex;
        ownerCost = cost;
        onOkRequested = okRequested;

        if (shopPanel != null) shopPanel.SetActive(true);
        if (GamePanel != null) GamePanel.SetActive(false);

        if (roundText != null) roundText.text = $"Round {currentRound}";
        RefreshCostUI(cost);
        RefreshOwnerPlayerUI();

        PrepareStickmanOverride();

        List<Skill> all = skillManager != null ? skillManager.GetAllSkills() : null;
        List<Skill> offers = PickRandomOffersFromAll(all, 6);

        BuildButtons(offers);

        // 처음엔 프리뷰 숨김
        Preview(null);

        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(() =>
            {
                if (shopPanel != null) shopPanel.SetActive(false);
                if (GamePanel != null) GamePanel.SetActive(true);
                StopClipPreview();
                onOkRequested?.Invoke();
            });
        }
    }

    public void RefreshCostUI(int newCost)
    {
        ownerCost = newCost;
        if (costText != null) costText.text = ownerCost.ToString();
    }

    // ================= Buttons =================
    private void BuildButtons(List<Skill> offers)
    {
        ClearButtons();
        if (perkButtonPrefab == null || perkButtonParent == null || offers == null) return;

        for (int i = 0; i < offers.Count; i++)
        {
            Skill skill = offers[i];
            Button btn = Instantiate(perkButtonPrefab, perkButtonParent);

            spawnedButtons.Add(btn);
            lastClickTime[btn] = -999f;

            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = skill != null ? skill.SkillName : "NULL";

            btn.onClick.AddListener(() => SkillChoice(btn, skill));
        }
    }

    private void SkillChoice(Button btn, Skill skill)
    {
        Preview(skill);

        float now = Time.unscaledTime;
        float prev = lastClickTime[btn];

        if (now - prev <= doubleClickThreshold)
        {
            int needCost = skill != null ? skill.skillCost : 0;
            if (ownerCost < needCost) return;

            if (skillManager != null)
            {
                skillManager.TryBuySkill(ownerIndex, skill);
            }

            ownerCost -= needCost;
            RefreshCostUI(ownerCost);

            lastClickTime[btn] = -999f;
            return;
        }

        lastClickTime[btn] = now;
    }

    // ================= Preview =================
    private void Preview(Skill skill)
    {
        if (previewRoot != null)
            previewRoot.SetActive(skill != null);

        if (skill == null)
        {
            if (previewNameText != null) previewNameText.text = "";
            if (previewCommandText != null) previewCommandText.text = "";
            if (previewCostText != null) previewCostText.text = "";
            return;
        }

        if (previewNameText != null) previewNameText.text = skill.skillName;
        if (previewCostText != null) previewCostText.text = skill.skillCost.ToString();
        if (previewCommandText != null)
            previewCommandText.text = BuildCommandString(skill.command);

        // UI 연출 애니메이션
        if (previewAnimator != null && !string.IsNullOrEmpty(previewTriggerName))
        {
            previewAnimator.ResetTrigger(previewTriggerName);
            previewAnimator.SetTrigger(previewTriggerName);
        }

        // stickman 애니메이션 프리뷰
        PlayClipDirectly(stickmanAnimator, skill.anim);

    }

    // ================= Stickman Preview =================
    private void PrepareStickmanOverride()
    {
        if (stickmanAnimator == null) return;
        if (stickmanAoc != null) return;

        stickmanBaseController = stickmanAnimator.runtimeAnimatorController;
        stickmanAoc = new AnimatorOverrideController(stickmanBaseController);
        stickmanAnimator.runtimeAnimatorController = stickmanAoc;
    }

    private void PlayStickmanPreview(Skill skill)
    {
        if (skill == null || skill.anim == null) return;
        if (stickmanAoc == null || stickmanAnimator == null) return;

        AnimationClip original = null;
        foreach (var pair in stickmanAoc.clips)
        {
            if (pair.originalClip != null && pair.originalClip.name == previewBaseClipName)
            {
                original = pair.originalClip;
                break;
            }
        }

        if (original == null)
        {
            Debug.LogWarning($"[ShopUI] Preview base clip '{previewBaseClipName}' not found.");
            return;
        }

        stickmanAoc[original] = skill.anim;

        stickmanAnimator.ResetTrigger(previewTriggerName);
        stickmanAnimator.SetTrigger(previewTriggerName);
    }

    // ================= Utils =================
    private string BuildCommandString(List<InputKey> command)
    {
        if (command == null || command.Count == 0) return "";

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < command.Count; i++)
        {
            if (i > 0) sb.Append(" , ");
            sb.Append(FlagsToString(command[i]));
        }
        return sb.ToString();
    }

    private string FlagsToString(InputKey key)
    {
        string raw = key.keyData.ToString();
        raw = raw.Replace(", ", " + ");
        raw = raw.Replace("WeekAttack", "Week Attack");
        raw = raw.Replace("StrongAttack", "Strong Attack");
        return raw;
    }

    private void ClearButtons()
    {
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null)
                Destroy(spawnedButtons[i].gameObject);
        }
        spawnedButtons.Clear();
        lastClickTime.Clear();
    }

    private void RefreshOwnerPlayerUI()
    {
        if (ownerPlayerText != null)
            ownerPlayerText.text = $"Player {ownerIndex + 1} Selecting";
    }

    private List<Skill> PickRandomOffersFromAll(List<Skill> all, int count)
    {
        List<Skill> result = new List<Skill>();
        if (all == null || all.Count == 0) return result;

        List<Skill> pool = new List<Skill>(all);
        int pick = Mathf.Min(count, pool.Count);

        for (int i = 0; i < pick; i++)
        {
            int r = UnityEngine.Random.Range(0, pool.Count);
            result.Add(pool[r]);
            pool.RemoveAt(r);
        }
        return result;
    }
    private void PlayClipDirectly(Animator animator, AnimationClip clip)//클립 미리보기
    {
        if (animator == null || clip == null) return;

        // 기존 그래프 정리
        if (previewGraph.IsValid())
        {
            previewGraph.Destroy();
        }

        // 새 PlayableGraph 생성
        previewGraph = PlayableGraph.Create("SkillPreviewGraph");
        previewGraph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);

        previewOutput = AnimationPlayableOutput.Create(
            previewGraph,
            "PreviewOutput",
            animator
        );

        previewClipPlayable = AnimationClipPlayable.Create(previewGraph, clip);
        previewClipPlayable.SetApplyFootIK(false);
        previewClipPlayable.SetApplyPlayableIK(false);
        previewClipPlayable.SetTime(0);
        previewClipPlayable.SetSpeed(1);

        previewOutput.SetSourcePlayable(previewClipPlayable);
        previewGraph.Play();
    }
    private void StopClipPreview()
    {
        if (previewGraph.IsValid())
        {
            previewGraph.Destroy();
        }
    }
}
