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

    private readonly List<Button> spawnedButtons = new List<Button>();
    private readonly Dictionary<Button, float> lastClickTime = new Dictionary<Button, float>();

    private int ownerIndex;
    private int ownerCost;

    private Action onOkRequested;
    private float doubleClickThreshold = 0.28f;

    // ===== PlayableGraph (상점 미리보기 전용) =====
    private PlayableGraph previewGraph;
    private AnimationClipPlayable previewClipPlayable;

    // ================= Open =================
    public void Open(int currentRound, int loserIndex, int cost, Action okRequested)
    {
        ownerIndex = loserIndex;
        ownerCost = cost;
        onOkRequested = okRequested;

        // 추가: Preview 스틱맨 루트 등록
        // previewRoot 전체를 루트로 써도 되고(소켓 경로가 previewRoot 아래에 있으면),
        // stickmanAnimator.transform.root 또는 stickmanAnimator.transform을 써도 됨.
        if (particleManager != null)
        {
            Transform previewWhoRoot = null;

            if (stickmanAnimator != null)
                previewWhoRoot = stickmanAnimator.transform;   // 스틱맨 본들이 이 밑에 있다면 이게 제일 정확
            else if (previewRoot != null)
                previewWhoRoot = previewRoot.transform;

            if (previewWhoRoot != null)
                particleManager.RegisterWhoRoot(WHO_PREVIEW, previewWhoRoot);
        }

        if (shopPanel != null) shopPanel.SetActive(true);
        if (GamePanel != null) GamePanel.SetActive(false);

        if (roundText != null) roundText.text = $"Round {currentRound}";
        RefreshCostUI(cost);
        RefreshOwnerPlayerUI();

        List<Skill> all = (skillManager != null) ? skillManager.GetAllSkills() : null;
        List<Skill> offers = PickRandomOffersFromAll(all, 6);

        BuildButtons(offers);

        // 처음엔 프리뷰 숨김(클릭하면 켜짐)
        Preview(null);

        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(() =>
            {
                StopClipPreview();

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

    // ================= Buttons =================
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
            lastClickTime[btn] = -999f; // -999f 는 “이 버튼은 지금 더블클릭 판정에서 제외하라” 라는 의미의 의도적인 더미 타임값

            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = (skill != null) ? skill.SkillName : "NULL";

            btn.onClick.AddListener(() => SkillChoice(btn, skill));
        }
    }

    private void SkillChoice(Button btn, Skill skill)
    {
        // 1) 단일 클릭: 프리뷰
        Preview(skill);

        // 2) 더블 클릭: 구매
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
            }

            // ShopUI가 코스트를 직접 관리하는 구조라 여기서 차감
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
        // 프리뷰 루트 활성/비활성
        if (previewRoot != null)
        {
            previewRoot.SetActive(skill != null);
        }

        if (skill == null)
        {
            StopClipPreview();

            if (previewNameText != null) previewNameText.text = "";
            if (previewCommandText != null) previewCommandText.text = "";
            if (previewCostText != null) previewCostText.text = "";
            return;
        }

        // 텍스트 갱신
        if (previewNameText != null) previewNameText.text = skill.skillName;
        if (previewCostText != null) previewCostText.text = skill.skillCost.ToString();

        if (previewCommandText != null)
        {
            previewCommandText.text = BuildCommandString(skill.command);
        }

        // stickman 클립 미리보기(AnimatorController/전이조건 무시)
        PlayClipPreview(skill.anim);
    }

    // ================= Stickman Clip Preview =================
    private void PlayClipPreview(AnimationClip clip)
    {
        if (stickmanAnimator == null) return;
        if (clip == null) return;

        // stickman이 previewRoot 아래에 있으면, previewRoot가 켜져도 내부 오브젝트가 꺼져있는 경우가 있음
        if (!stickmanAnimator.gameObject.activeInHierarchy)
        {
            stickmanAnimator.gameObject.SetActive(true);
        }

        // 기존 프리뷰 정리(겹침 방지)
        StopClipPreview();

        // 새 PlayableGraph 생성
        previewGraph = PlayableGraph.Create("ShopSkillPreviewGraph");
        previewGraph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);

        var output = AnimationPlayableOutput.Create(previewGraph, "ShopPreviewOutput", stickmanAnimator);

        previewClipPlayable = AnimationClipPlayable.Create(previewGraph, clip);
        previewClipPlayable.SetApplyFootIK(false);
        previewClipPlayable.SetApplyPlayableIK(false);

        // 클릭할 때마다 0초부터 재생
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
        StopClipPreview();

        // 추가: Preview who 등록 해제
        if (particleManager != null)
            particleManager.UnregisterWhoRoot(WHO_PREVIEW);
    }

    private void OnDestroy()//프리뷰 예외처리들
    {
        StopClipPreview();

        // 추가: Preview who 등록 해제
        if (particleManager != null)
            particleManager.UnregisterWhoRoot(WHO_PREVIEW);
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

    private List<Skill> PickRandomOffersFromAll(List<Skill> all, int count)//전체스킬중 상점 출현 스킬 선택
    {
        List<Skill> result = new List<Skill>();
        if (all == null || all.Count == 0) return result;

        // ===== 이미 보유한 스킬 제외용 Set 구성 =====
        HashSet<Skill> owned = new HashSet<Skill>();

        // SkillManager가 ownerIndex의 해금 스킬을 반환해준다는 전제
        // (아래 2)에서 SkillManager에 함수 추가 예시 제공)
        if (skillManager != null)
        {
            List<Skill> unlocked = skillManager.GetUnlockedSkills(ownerIndex);
            if (unlocked != null)
            {
                for (int i = 0; i < unlocked.Count; i++)
                {
                    if (unlocked[i] != null) owned.Add(unlocked[i]);
                }
            }
        }

        // null 제거 + 풀 생성 (이미 보유한 스킬은 제외)
        List<Skill> pool = new List<Skill>();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] == null) continue;
            if (owned.Contains(all[i])) continue; // 이미 보유한 스킬이면 상점 풀에서 제외
            pool.Add(all[i]);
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
