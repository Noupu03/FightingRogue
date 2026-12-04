using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UltimateGaugeTicks : MonoBehaviour
{
    [Header("Target Slider (Ultimate Gauge)")]
    [SerializeField] private Slider targetSlider;

    [Header("Tick Parent (usually the same as Slider's Fill Area or Background)")]
    [SerializeField] private RectTransform tickRoot;

    [Header("Tick Visual")]
    [SerializeField] private Sprite tickSprite;
    [SerializeField] private float tickWidth = 3f;
    [SerializeField] private float tickHeight = 18f;

    [Header("Tick Color")]
    [SerializeField] private Color tickOffColor = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField] private Color tickOnColor = new Color(1f, 1f, 1f, 1f);

    [Header("Stack Rule")]
    [SerializeField] private int maxGauge = 1000;
    [SerializeField] private int stackCount = 5; // 5칸
    [SerializeField] private bool highlightByCurrentValue = true; // true면 현재 게이지에 따라 틱 색을 켬/끔

    private readonly List<Image> tickImages = new List<Image>(4);

    void Reset()
    {
        // 자동 세팅 시도
        if (targetSlider == null) targetSlider = GetComponent<Slider>();
        if (tickRoot == null && targetSlider != null)
        {
            // Fill Area가 있으면 그걸 우선 사용
            Transform fillArea = targetSlider.transform.Find("Fill Area");
            if (fillArea != null) tickRoot = fillArea.GetComponent<RectTransform>();
            if (tickRoot == null) tickRoot = targetSlider.GetComponent<RectTransform>();
        }
    }

    void Awake()
    {
        EnsureReferences();
        BuildTicks();
        UpdateTicks();
    }

    void OnEnable()
    {
        EnsureReferences();
        BuildTicks();
        UpdateTicks();
    }

    void Update()
    {
        if (!highlightByCurrentValue) return;
        UpdateTicks();
    }

    private void EnsureReferences()
    {
        if (targetSlider == null) targetSlider = GetComponent<Slider>();
        if (tickRoot == null)
        {
            if (targetSlider != null)
            {
                Transform fillArea = targetSlider.transform.Find("Fill Area");
                if (fillArea != null) tickRoot = fillArea.GetComponent<RectTransform>();
                if (tickRoot == null) tickRoot = targetSlider.GetComponent<RectTransform>();
            }
        }
    }

    private void BuildTicks()
    {
        if (targetSlider == null) return;
        if (tickRoot == null) return;

        // 5칸이면 틱은 4개
        int tickCount = Mathf.Max(0, stackCount - 1);
        if (tickCount == 0) return;

        // 이미 만들어져 있으면 재사용
        if (tickImages.Count == tickCount && tickImages[0] != null)
        {
            LayoutTicks();
            return;
        }

        // 기존 생성물 제거(안전)
        for (int i = tickRoot.childCount - 1; i >= 0; i--)
        {
            Transform c = tickRoot.GetChild(i);
            if (c != null && c.name.StartsWith("UltTick_"))
                Destroy(c.gameObject);
        }
        tickImages.Clear();

        for (int i = 1; i <= tickCount; i++)
        {
            GameObject go = new GameObject($"UltTick_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(tickRoot, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(tickWidth, tickHeight);

            Image img = go.GetComponent<Image>();
            img.sprite = tickSprite;
            img.color = tickOffColor;

            tickImages.Add(img);
        }

        LayoutTicks();
    }

    private void LayoutTicks()
    {
        if (tickRoot == null) return;

        int tickCount = Mathf.Max(0, stackCount - 1);
        if (tickImages.Count != tickCount) return;

        // tickRoot의 폭 기준으로 배치
        float w = tickRoot.rect.width;
        if (w <= 0f)
        {
            // 레이아웃 갱신 후 다시 시도할 수도 있지만, 여기선 그냥 리턴
            return;
        }

        // 5칸이면 1/5,2/5,3/5,4/5 위치
        for (int i = 1; i <= tickCount; i++)
        {
            float t = (float)i / (float)stackCount; // 0.2,0.4,0.6,0.8
            float x = w * t;

            RectTransform rt = tickImages[i - 1].rectTransform;
            Vector2 pos = rt.anchoredPosition;
            pos.x = x;
            pos.y = 0f;
            rt.anchoredPosition = pos;
        }
    }

    private void UpdateTicks()
    {
        if (targetSlider == null) return;

        int tickCount = Mathf.Max(0, stackCount - 1);
        if (tickImages.Count != tickCount) return;

        int currentValue = Mathf.RoundToInt(targetSlider.value);

        // 0~4 스택으로 계산(1000/5=200)
        int stackSize = Mathf.Max(1, maxGauge / Mathf.Max(1, stackCount));
        int currentStack = currentValue / stackSize;
        currentStack = Mathf.Clamp(currentStack, 0, stackCount - 1);

        // 틱 i는 "i스택에 도달했는가"로 켬 (틱1=200, 틱2=400...)
        for (int i = 1; i <= tickCount; i++)
        {
            bool on = (currentStack >= i);
            tickImages[i - 1].color = on ? tickOnColor : tickOffColor;
        }
    }

    // 외부에서 강제로 갱신하고 싶을 때(예: GameManager에서 라운드 시작 시)
    public void RefreshNow()
    {
        LayoutTicks();
        UpdateTicks();
    }
}
