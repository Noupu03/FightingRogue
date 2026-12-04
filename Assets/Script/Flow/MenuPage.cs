using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 항목이 세로로 쌓이는 메뉴 한 장
public class MenuPage
{
    private static readonly Vector2 ButtonSize = new Vector2(560f, 80f);

    private readonly List<Selectable> items = new List<Selectable>();
    private readonly GameObject root;

    public Transform Content => root.transform;

    public Action Opened;             // 화면을 열 때마다 내용을 새로 채운다.
    public Action CustomNavigation;   // 세로 한 줄이 아닌 화면의 방향키 연결
    public Selectable DefaultItem;    // 처음 선택할 항목. 없으면 첫 항목

    public MenuPage(Transform parent, string name, float spacing = 18f)
    {
        RectTransform rect = FlowUI.CreateRect(name, parent);
        FlowUI.Stretch(rect);

        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = spacing;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        root = rect.gameObject;
        root.SetActive(false);
    }

    public TextMeshProUGUI Text(string content, float size, Color color, float height)
    {
        return FlowUI.CreateText(Content, content, size, color, new Vector2(1500f, height));
    }

    public Button Button(string label, UnityAction onClick)
    {
        Button button = FlowUI.CreateButton(Content, label, onClick, ButtonSize);
        Add(button);
        return button;
    }

    // 키보드로 고를 수 있는 항목. 추가한 순서대로 위에서 아래로 이동한다.
    public void Add(Selectable item)
    {
        items.Add(item);
    }

    public void Show()
    {
        root.SetActive(true);
        Opened?.Invoke();

        if (CustomNavigation != null) CustomNavigation();
        else LinkNavigation();

        SelectFirst(true);
    }

    public void Hide()
    {
        root.SetActive(false);
    }

    // 빈 곳을 클릭해 선택이 풀려도 키보드 조작이 끊기지 않게 한다.
    public void KeepSelection()
    {
        EventSystem events = EventSystem.current;
        if (events == null || events.alreadySelecting) return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(Content)) return;

        SelectFirst(false);
    }

    private void SelectFirst(bool reset)
    {
        EventSystem events = EventSystem.current;
        Selectable first = DefaultItem != null ? DefaultItem : items.Count > 0 ? items[0] : null;
        if (events == null || first == null) return;

        if (reset) events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(first.gameObject);
    }

    // 방향키 이동이 이 메뉴 밖(뒤에 가려진 화면)으로 나가지 않게 연결을 직접 지정한다.
    private void LinkNavigation()
    {
        int count = items.Count;
        for (int i = 0; i < count; i++)
        {
            Navigation navigation = items[i].navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = items[(i - 1 + count) % count];
            navigation.selectOnDown = items[(i + 1) % count];
            items[i].navigation = navigation;
        }
    }
}
