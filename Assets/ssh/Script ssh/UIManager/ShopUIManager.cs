using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Playables;
using UnityEngine.UI;

// 라운드에서 진 플레이어의 상점
public class ShopUIManager : MonoBehaviour
{
    private const string PreviewWho = "Preview";
    private const int OfferCount = 6;
    private const float InputDelaySeconds = 0.6f; // 대전 중 연타하던 입력으로 사지 않게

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
    [SerializeField] private ParticleManager particleManager;

    private class Item
    {
        public Button button;
        public TMP_Text label;
        public ShopOffer offer;
    }

    private readonly List<Item> items = new List<Item>();
    private Item armed; // 한 번 더 누르면 사는 상품
    private int owner;
    private float openedAt;
    private Action closed;
    private TextMeshProUGUI hint;
    private PlayableGraph previewGraph;

    private bool Ready => Time.unscaledTime - openedAt >= InputDelaySeconds;

    public void Open(int round, int loser, Action onClosed)
    {
        owner = loser;
        closed = onClosed;
        openedAt = Time.unscaledTime;

        RegisterPreviewRoot();
        SetShopVisible(true);
        Prepare();

        roundText.text = $"ROUND {round}";
        ownerPlayerText.text = $"PLAYER {owner + 1} 의 상점";
        ownerPlayerText.color = owner == 0 ? FlowUI.P1 : FlowUI.P2;
        hint.text = "선택: WASD·방향키   구매: Enter 또는 " +
            $"{KeyBindings.Label(KeyBindings.Maps[owner], "weekAttack")}   마우스: 클릭한 뒤 한 번 더 클릭";

        BuildItems(PickOffers());
        RefreshCost();
        armed = null;
        ShowPreview(null, null);
        Select(FirstChoice());
    }

    // 씬에 있는 상점 화면을 처음 열 때 한 번 손본다.
    private void Prepare()
    {
        if (hint != null) return;

        foreach (TMP_Text text in shopPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            UseMenuFont(text);
        }

        TMP_Text costLabel = costText.transform.parent.GetComponent<TMP_Text>();
        if (costLabel != null) costLabel.text = "코스트";

        var okRect = (RectTransform)okButton.transform;
        okRect.sizeDelta = new Vector2(280f, 64f);
        TMP_Text okLabel = okButton.GetComponentInChildren<TMP_Text>(true);
        okLabel.text = "다음 라운드";
        okButton.onClick.AddListener(Close);
        Style(okButton, okLabel);

        // 설명이 두세 줄이 되므로 구분선 아래에서 시작하는 넓은 칸으로 바꾼다.
        previewNameText.rectTransform.sizeDelta = new Vector2(360f, 50f);
        RectTransform command = previewCommandText.rectTransform;
        command.pivot = new Vector2(0.5f, 1f);
        command.anchoredPosition = new Vector2(0f, -128f);
        command.sizeDelta = new Vector2(340f, 150f);
        // 씬의 글상자는 여백이 음수라서 칸보다 넓게 줄바꿈되어 카드 밖으로 글이 나간다.
        previewCommandText.margin = Vector4.zero;
        previewCommandText.alignment = TextAlignmentOptions.Top;
        previewCommandText.enableAutoSizing = true;
        previewCommandText.fontSizeMin = 16f;
        previewCommandText.fontSizeMax = 25f;
        previewCostText.rectTransform.sizeDelta = new Vector2(360f, 50f);

        hint = FlowUI.CreateText(shopPanel.transform, "", 28f, FlowUI.Subtle, Vector2.zero);
        FlowUI.SetAnchors(hint.rectTransform, new Vector2(0.4f, 0.07f), new Vector2(0.99f, 0.17f));
    }

    // 후처리의 번짐 때문에 밝은 버튼의 어두운 글자는 묻히므로, 메뉴와 같은 어두운 버튼으로 칠한다.
    private static void Style(Button button, TMP_Text label)
    {
        button.image.color = Color.white;
        ColorBlock colors = button.colors;
        colors.normalColor = FlowUI.Panel;
        colors.highlightedColor = Color.Lerp(FlowUI.Panel, FlowUI.Subtle, 0.3f);
        colors.selectedColor = FlowUI.Accent;
        colors.pressedColor = FlowUI.Accent * 0.8f;
        colors.disabledColor = FlowUI.Panel * 0.6f;
        button.colors = colors;
        label.color = Color.white;
    }

    private static void UseMenuFont(TMP_Text text)
    {
        FlowAssets assets = FlowAssets.Instance;
        if (assets != null && assets.font != null) text.font = assets.font;
    }

    private List<ShopOffer> PickOffers()
    {
        List<ShopOffer> pool = skillManager.GetAvailableOffers(owner);
        var picked = new List<ShopOffer>();
        while (picked.Count < OfferCount && pool.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            picked.Add(pool[index]);
            pool.RemoveAt(index);
        }
        return picked;
    }

    private void BuildItems(List<ShopOffer> offers)
    {
        foreach (Item old in items) Destroy(old.button.gameObject);
        items.Clear();

        foreach (ShopOffer offer in offers)
        {
            Button button = Instantiate(perkButtonPrefab, perkButtonParent);
            var item = new Item
            {
                button = button,
                label = button.GetComponentInChildren<TMP_Text>(true),
                offer = offer
            };

            UseMenuFont(item.label);
            item.label.enableAutoSizing = true;
            item.label.fontSizeMin = 18f;
            item.label.fontSizeMax = 30f;
            item.label.text = $"{offer.Title}\n<size=75%>코스트 {offer.cost}</size>";
            Style(button, item.label);

            button.onClick.AddListener(() => Click(item));
            button.gameObject.AddComponent<ShopOfferButton>().selected = byKeyboard => Choose(item, byKeyboard);
            items.Add(item);
        }
    }

    // 키보드로 옮겨 간 상품은 바로 살 수 있고, 마우스는 첫 클릭이 확인이다.
    private void Choose(Item item, bool byKeyboard)
    {
        armed = byKeyboard ? item : null;
        ShowPreview(item, null);
    }

    private void Click(Item item)
    {
        if (!Ready) return;

        if (armed != item)
        {
            armed = item;
            ShowPreview(item, null);
            return;
        }

        if (!skillManager.TryBuy(owner, item.offer))
        {
            ShowPreview(item, "코스트가 모자랍니다");
            return;
        }

        armed = null;
        item.button.interactable = false;
        item.label.text = $"{item.offer.Title}\n<size=75%>구매 완료</size>";
        RefreshCost();
        ShowPreview(item, "구매했습니다");
    }

    private void RefreshCost()
    {
        costText.text = skillManager.Players.GetCost(owner).ToString();
    }

    private void Update()
    {
        if (!shopPanel.activeInHierarchy || MatchMenu.IsPaused) return;

        EventSystem events = EventSystem.current;
        if (events == null || events.alreadySelecting) return;

        GameObject selected = events.currentSelectedGameObject;
        bool usable = selected != null && selected.transform.IsChildOf(shopPanel.transform)
            && selected.TryGetComponent(out Selectable current) && current.IsInteractable();
        if (!usable)
        {
            Select(FirstChoice());
            return;
        }

        if (Ready && OwnerPressedAttack())
        {
            ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
        }
    }

    private bool OwnerPressedAttack()
    {
        string path = KeyBindings.GetPath(KeyBindings.Maps[owner], "weekAttack");
        return InputSystem.FindControl(path) is ButtonControl key && key.wasPressedThisFrame;
    }

    private Selectable FirstChoice()
    {
        foreach (Item item in items)
        {
            if (item.button != null && item.button.interactable) return item.button;
        }
        return okButton;
    }

    private static void Select(Selectable target)
    {
        EventSystem events = EventSystem.current;
        if (events == null) return;
        events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(target.gameObject);
    }

    private void Close()
    {
        if (!Ready) return;

        StopClipPreview();
        SetShopVisible(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        closed?.Invoke();
    }

    // ===== 미리보기 =====

    private void ShowPreview(Item item, string notice)
    {
        previewRoot.SetActive(item != null);
        if (item == null)
        {
            StopClipPreview();
            previewNameText.text = "";
            previewCommandText.text = "";
            previewCostText.text = "";
            return;
        }

        Skill skill = item.offer.skill;
        string command = CommandText.Format(skill.command);
        if (item.offer.type == ShopOffer.OfferType.ReduceCommand && item.button.interactable
            && skillManager.Players.TryPreviewReduce(owner, skill, out List<InputKey> reduced))
        {
            command = $"{command}\n▶ {CommandText.Format(reduced)}";
        }

        previewNameText.text = item.offer.Title;
        previewCommandText.text = string.IsNullOrEmpty(skill.description)
            ? command
            : $"{command}\n<size=75%>{skill.description}</size>";
        previewCostText.text = notice ?? $"코스트 {item.offer.cost}";

        PlayClipPreview(skill.anim);
    }

    private void PlayClipPreview(AnimationClip clip)
    {
        if (stickmanAnimator == null || clip == null)
        {
            StopClipPreview();
            return;
        }
        // 같은 클립이 이미 돌고 있으면 처음부터 다시 틀지 않는다.
        if (previewGraph.IsValid() && playingClip == clip) return;

        stickmanAnimator.gameObject.SetActive(true);
        StopClipPreview();

        previewGraph = PlayableGraph.Create("ShopSkillPreview");
        previewGraph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);

        var output = AnimationPlayableOutput.Create(previewGraph, "ShopPreview", stickmanAnimator);
        var playable = AnimationClipPlayable.Create(previewGraph, clip);
        playable.SetApplyFootIK(false);
        playable.SetApplyPlayableIK(false);
        output.SetSourcePlayable(playable);
        previewGraph.Play();
        playingClip = clip;
    }

    private AnimationClip playingClip;

    private void StopClipPreview()
    {
        if (previewGraph.IsValid()) previewGraph.Destroy();
        playingClip = null;
    }

    private void SetShopVisible(bool visible)
    {
        shopPanel.SetActive(visible);
        if (GamePanel != null) GamePanel.SetActive(!visible);
    }

    private void RegisterPreviewRoot()
    {
        if (particleManager == null) return;

        Transform root = stickmanAnimator != null ? stickmanAnimator.transform : previewRoot.transform;
        particleManager.RegisterWhoRoot(PreviewWho, root);
    }

    private void OnDisable()
    {
        StopClipPreview();
        if (particleManager != null) particleManager.UnregisterWhoRoot(PreviewWho);
    }
}
