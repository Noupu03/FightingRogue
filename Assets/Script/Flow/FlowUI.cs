using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 메뉴 화면을 코드로 만드는 도우미
public static class FlowUI
{
    public static readonly Color Background = new Color32(14, 16, 24, 255);
    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.85f);
    public static readonly Color Panel = new Color32(38, 43, 60, 255);
    public static readonly Color Accent = new Color32(235, 120, 20, 255);
    public static readonly Color Subtle = new Color32(170, 178, 200, 255);
    public static readonly Color P1 = new Color(1f, 0.5f, 0f, 1f);
    public static readonly Color P2 = new Color(0.2f, 0.7f, 1f, 1f);

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        ScaleWithScreen(go.GetComponent<CanvasScaler>());
        return canvas;
    }

    // 1920x1080 기준으로 화면 크기에 맞춰 늘이고 줄인다.
    public static void ScaleWithScreen(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
        go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        SetAnchors(rect, Vector2.zero, Vector2.one);
    }

    public static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static Image CreateImage(string name, Transform parent, Color color)
    {
        RectTransform rect = CreateRect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string content, float size, Color color, Vector2 box)
    {
        RectTransform rect = CreateRect("Text", parent);
        rect.sizeDelta = box;

        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        FlowAssets assets = FlowAssets.Instance;
        if (assets != null && assets.font != null) text.font = assets.font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    public static Button CreateButton(Transform parent, string label, UnityAction onClick, Vector2 size)
    {
        Image image = CreateImage(label, parent, Color.white);
        image.rectTransform.sizeDelta = size;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = Colors(Panel);
        button.onClick.AddListener(onClick);
        image.gameObject.AddComponent<SelectOnHover>();

        TextMeshProUGUI text = CreateText(image.transform, label, 36f, Color.white, Vector2.zero);
        Stretch(text.rectTransform);
        return button;
    }

    public static Slider CreateSlider(Transform parent, Vector2 size, int max, int value, UnityAction<float> onChanged)
    {
        RectTransform root = CreateRect("Slider", parent);
        root.sizeDelta = size;

        Image back = CreateImage("Background", root, Panel);
        SetAnchors(back.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));

        RectTransform fillArea = CreateRect("Fill Area", root);
        SetAnchors(fillArea, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
        Image fill = CreateImage("Fill", fillArea, Accent);
        fill.rectTransform.sizeDelta = Vector2.zero;

        RectTransform handleArea = CreateRect("Handle Slide Area", root);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(12f, 0f);
        handleArea.offsetMax = new Vector2(-12f, 0f);
        Image handle = CreateImage("Handle", handleArea, Color.white);
        handle.rectTransform.sizeDelta = new Vector2(24f, 0f);

        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.colors = Colors(Color.white);
        slider.minValue = 0f;
        slider.maxValue = max;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChanged);
        root.gameObject.AddComponent<SelectOnHover>();
        return slider;
    }

    private static ColorBlock Colors(Color normal)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        // 강조색은 선택된 항목 하나에만 쓰고, 커서가 올라가 있기만 한 항목은 옅게 표시한다.
        colors.highlightedColor = Color.Lerp(normal, Subtle, 0.3f);
        colors.selectedColor = Accent;
        colors.pressedColor = Accent * 0.8f;
        colors.disabledColor = normal * 0.6f;
        colors.fadeDuration = 0.05f;
        return colors;
    }
}

// 마우스를 움직여 올린 항목을 선택 상태로 맞춘다.
// 화면이 바뀌며 가만히 있던 커서 밑에 들어온 항목은 선택하지 않는다(Enter 로 잘못 누르는 것 방지).
public class SelectOnHover : MonoBehaviour, IPointerMoveHandler
{
    public void OnPointerMove(PointerEventData eventData)
    {
        EventSystem events = EventSystem.current;
        if (events == null || events.alreadySelecting || events.currentSelectedGameObject == gameObject) return;
        events.SetSelectedGameObject(gameObject);
    }
}
