using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Playables;     // 상점 미리보기 전용
using UnityEngine.Animations;    // 상점 미리보기 전용

public class ShopUIManager : MonoBehaviour//상점 UI 관련 전반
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

    [Header("Preview Stickman")]
    [SerializeField] private Animator stickmanAnimator;

    [Header("Top UI")]
    [SerializeField] private TextMeshProUGUI roundText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI ownerPlayerText;

    [Header("Bottom")]
    [SerializeField] private Button okButton;

    [Header("Refs")]
    [SerializeField] private SkillManager skillManager;

    // 추가: 프리뷰 VFX를 위해 ParticleManager 참조
    [SerializeField] private ParticleManager particleManager;

    // 추가: Preview who 별칭
    private const string WHO_PREVIEW = "Preview";

    // ===== 상수(밸런스/룰) =====
    private const int OFFER_COUNT = 6;
    private const int REDUCE_COST = 3;           // 커맨드 줄이기 구매 코스트(요청사항)
    private const float DOUBLE_CLICK_THRESHOLD = 0.28f;

    private readonly List<Button> spawnedButtons = new List<Button>();
    private readonly Dictionary<Button, float> lastClickTime = new Dictionary<Button, float>();

    private int ownerIndex;
    private int ownerCost;

    private Action onOkRequested;

    // ===== PlayableGraph (상점 미리보기 전용) =====
    private PlayableGraph previewGraph;
    private AnimationClipPlayable previewClipPlayable;

    // ================= Open =================
    public void Open(int currentRound, int loserIndex, int cost, Action okRequested)
    {
        ownerIndex = loserIndex;
        ownerCost = cost;
        onOkRequested = okRequested;

        RegisterPreviewWhoRoot();

        SetShopVisible(true);

        if (roundText != null) roundText.text = $"Round {currentRound}";
        RefreshCostUI(ownerCost);
        RefreshOwnerPlayerUI();

        List<Skill> all = (skillManager != null) ? skillManager.GetAllSkills() : null;
        List<ShopOffer> offers = PickRandomOffers(all, OFFER_COUNT, ownerIndex);

        BuildButtons(offers);

        // 처음엔 프리뷰 숨김(클릭하면 켜짐)
        Preview(null);

        HookOkButton();
    }

    public void RefreshCostUI(int newCost)
    {
        ownerCost = newCost;
        if (costText != null) costText.text = ownerCost.ToString();
    }

    // ================= Buttons =================
    private void BuildButtons(List<ShopOffer> offers)
    {
        ClearButtons();
        if (perkButtonPrefab == null || perkButtonParent == null) return;
        if (offers == null) return;

        for (int i = 0; i < offers.Count; i++)
        {
            ShopOffer offer = offers[i];

            Button btn = Instantiate(perkButtonPrefab, perkButtonParent);
            spawnedButtons.Add(btn);

            // -999f 는 “이 버튼은 지금 더블클릭 판정에서 제외하라” 라는 의미의 의도적인 더미 타임값
            lastClickTime[btn] = -999f;

            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = (offer != null) ? offer.displayName : "NULL";

            btn.onClick.AddListener(() => OfferChoice(btn, offer));
        }
    }

    private void OfferChoice(Button btn, ShopOffer offer)
    {
        // 1) 단일 클릭: 프리뷰
        Preview(offer);

        // 2) 더블 클릭: 구매
        float now = Time.unscaledTime;
        float prev = lastClickTime.TryGetValue(btn, out float t) ? t : -999f;

        if (now - prev <= DOUBLE_CLICK_THRESHOLD)
        {
            if (TryBuyOffer(offer)) btn.interactable = false;
            lastClickTime[btn] = -999f;
            return;
        }

        lastClickTime[btn] = now;
    }

    private bool TryBuyOffer(ShopOffer offer)
    {
        if (offer == null) return false;

        int needCost = offer.cost;

        // 코스트 부족이면 구매 불가
        if (ownerCost < needCost) return false;

        // 구매 처리(효과 적용)
        bool ok = false;
        if (skillManager != null)
        {
            ok = skillManager.TryApplyOffer(ownerIndex, offer);
        }

        // 성공시에만 차감
        if (ok)
        {
            skillManager.SpendCost(ownerIndex, needCost);
            ownerCost -= needCost;
            RefreshCostUI(ownerCost);
        }

        return ok;
    }

    // ================= Preview =================
    private void Preview(ShopOffer offer)
    {
        if (previewRoot != null) previewRoot.SetActive(offer != null);

        if (offer == null)
        {
            StopClipPreview();
            SetPreviewTexts("", "", "");
            return;
        }

        Skill previewSkill = GetPreviewSkillFromOffer(offer);

        string name = offer.displayName ?? "";
        string cost = offer.cost.ToString();
        string command = "";

        if (previewSkill != null)
        {
            command = BuildCommandString(previewSkill.command);
            PlayClipPreview(previewSkill.anim);
        }
        else
        {
            StopClipPreview();
        }

        SetPreviewTexts(name, command, cost);
    }

    private Skill GetPreviewSkillFromOffer(ShopOffer offer)
    {
        if (offer == null) return null;

        if (offer.type == ShopOffer.OfferType.UnlockSkill) return offer.skill;
        if (offer.type == ShopOffer.OfferType.ReduceCommand) return offer.targetSkill;

        return null;
    }

    private void SetPreviewTexts(string name, string command, string cost)
    {
        if (previewNameText != null) previewNameText.text = name;
        if (previewCommandText != null) previewCommandText.text = command;
        if (previewCostText != null) previewCostText.text = cost;
    }

    // ================= Stickman Clip Preview =================
    private void PlayClipPreview(AnimationClip clip)
    {
        if (stickmanAnimator == null) return;
        if (clip == null) return;

        if (!stickmanAnimator.gameObject.activeInHierarchy)
        {
            stickmanAnimator.gameObject.SetActive(true);
        }

        StopClipPreview();

        previewGraph = PlayableGraph.Create("ShopSkillPreviewGraph");
        previewGraph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);

        var output = AnimationPlayableOutput.Create(previewGraph, "ShopPreviewOutput", stickmanAnimator);

        previewClipPlayable = AnimationClipPlayable.Create(previewGraph, clip);
        previewClipPlayable.SetApplyFootIK(false);
        previewClipPlayable.SetApplyPlayableIK(false);

        previewClipPlayable.SetTime(0);
        previewClipPlayable.SetSpeed(1);

        output.SetSourcePlayable(previewClipPlayable);
        previewGraph.Play();
    }

    private void StopClipPreview()
    {
        if (previewGraph.IsValid())
        {
            previewGraph.Destroy();
        }
    }

    private void OnDisable()//프리뷰 예외처리들
    {
        CleanupPreviewAndWho();
    }

    private void OnDestroy()//프리뷰 예외처리들
    {
        CleanupPreviewAndWho();
    }

    // ================= Utils =================
    private string BuildCommandString(List<InputKey> command)//커맨드 string으로 불러옴
    {
        if (command == null || command.Count == 0) return "";

        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        for (int i = 0; i < command.Count; i++)
        {
            if (i > 0)
                sb.Append(" , ");

            sb.Append(FlagsToString(command[i]));
        }

        return sb.ToString();
    }

    private string FlagsToString(InputKey key)
    {
        // 키데이터를 string로 바꿈
        string raw = key.keyData.ToString();

        raw = raw.Replace(", ", " + ");
        raw = raw.Replace("WeekAttack", "Week Attack");
        raw = raw.Replace("StrongAttack", "Strong Attack");

        return raw;
    }

    private void ClearButtons()//오른쪽 퍽버튼 클리어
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

    private void RefreshOwnerPlayerUI()//상점 선택중인 플레이어 표시
    {
        if (ownerPlayerText == null) return;
        ownerPlayerText.text = $"Player {ownerIndex + 1} Selecting";
    }

    private List<ShopOffer> PickRandomOffers(List<Skill> all, int count, int playerIndex)
    {
        List<ShopOffer> result = new List<ShopOffer>();
        if (all == null || all.Count == 0) return result;

        // ===== 이미 보유한 스킬 제외용 Set 구성 =====
        HashSet<Skill> owned = GetOwnedSkillSet(playerIndex);

        // ===== 풀 구성 =====
        List<ShopOffer> pool = new List<ShopOffer>();

        // 1) UnlockSkill
        for (int i = 0; i < all.Count; i++)
        {
            Skill s = all[i];
            if (s == null) continue;
            if (owned.Contains(s)) continue; // 이미 보유한 스킬이면 상점 풀에서 제외
            pool.Add(ShopOffer.MakeUnlock(s));
        }

        // 2) ReduceCommand(언락된 스킬 중 후보만)
        if (skillManager != null)
        {
            List<Skill> reducibles = skillManager.GetReducibleSkillsForShop(playerIndex);
            if (reducibles != null)
            {
                for (int i = 0; i < reducibles.Count; i++)
                {
                    if (reducibles[i] == null) continue;
                    pool.Add(ShopOffer.MakeReduce(reducibles[i], REDUCE_COST));
                }
            }
        }

        // ===== 랜덤 픽(중복 방지) =====
        int pick = Mathf.Min(count, pool.Count);
        for (int i = 0; i < pick; i++)
        {
            int r = UnityEngine.Random.Range(0, pool.Count);
            result.Add(pool[r]);
            pool.RemoveAt(r);
        }

        return result;
    }

    private HashSet<Skill> GetOwnedSkillSet(int playerIndex)
    {
        HashSet<Skill> owned = new HashSet<Skill>();

        if (skillManager == null) return owned;

        List<Skill> unlocked = skillManager.GetUnlockedSkills(playerIndex);
        if (unlocked == null) return owned;

        for (int i = 0; i < unlocked.Count; i++)
        {
            if (unlocked[i] != null) owned.Add(unlocked[i]);
        }

        return owned;
    }

    private void HookOkButton()
    {
        if (okButton == null) return;

        okButton.onClick.RemoveAllListeners();
        okButton.onClick.AddListener(() =>
        {
            StopClipPreview();
            SetShopVisible(false);
            onOkRequested?.Invoke();
        });
    }

    private void SetShopVisible(bool visible)
    {
        if (shopPanel != null) shopPanel.SetActive(visible);
        if (GamePanel != null) GamePanel.SetActive(!visible);
    }

    private void RegisterPreviewWhoRoot()
    {
        if (particleManager == null) return;

        Transform previewWhoRoot = null;

        if (stickmanAnimator != null) previewWhoRoot = stickmanAnimator.transform;
        else if (previewRoot != null) previewWhoRoot = previewRoot.transform;

        if (previewWhoRoot != null)
            particleManager.RegisterWhoRoot(WHO_PREVIEW, previewWhoRoot);
    }

    private void CleanupPreviewAndWho()
    {
        StopClipPreview();

        if (particleManager != null)
            particleManager.UnregisterWhoRoot(WHO_PREVIEW);
    }
}
