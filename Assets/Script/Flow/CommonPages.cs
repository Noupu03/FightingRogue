using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 타이틀과 일시정지 메뉴가 함께 쓰는 설정 화면과 조작법 화면
public static class CommonPages
{
    public static MenuPage Settings(Transform parent, UnityAction onBack)
    {
        var page = new MenuPage(parent, "Settings");
        page.Text("설정", 72f, Color.white, 120f);

        VolumeRow(page, "전체 음량", GameSettings.Master, value => GameSettings.Master = value);
        VolumeRow(page, "배경음 음량", GameSettings.Bgm, value => GameSettings.Bgm = value);
        VolumeRow(page, "효과음 음량", GameSettings.Sfx, value => GameSettings.Sfx = value);

        Button mode = null;
        Button resolution = null;

        void Refresh()
        {
            Label(mode, "화면 모드: " + (GameSettings.Windowed ? "창 모드" : "전체 화면"));
            Vector2Int size = GameSettings.Resolution;
            Label(resolution, $"해상도: {size.x} x {size.y}");
        }

        mode = page.Button("", () =>
        {
            GameSettings.SetDisplay(!GameSettings.Windowed, GameSettings.Resolution);
            Refresh();
        });

        resolution = page.Button("", () =>
        {
            List<Vector2Int> choices = GameSettings.ResolutionChoices();
            int next = (choices.IndexOf(GameSettings.Resolution) + 1) % choices.Count;
            GameSettings.SetDisplay(GameSettings.Windowed, choices[next]);
            Refresh();
        });

        page.Button("뒤로", onBack);
        Refresh();
        return page;
    }

    public static MenuPage Controls(Transform parent, UnityAction onBack)
    {
        var page = new MenuPage(parent, "Controls", 6f);
        page.Text("조작법", 72f, Color.white, 120f);

        KeyRow(page, "동작", "PLAYER 1", "PLAYER 2", FlowUI.Subtle);
        KeyRow(page, "이동 / 앉기", "W A S D", "방향키", Color.white);
        KeyRow(page, "점프", "K", "숫자패드 2", Color.white);
        KeyRow(page, "약공격", "J", "숫자패드 1", Color.white);
        KeyRow(page, "강공격", "U", "숫자패드 4", Color.white);
        KeyRow(page, "방어", "L", "숫자패드 3", Color.white);
        KeyRow(page, "궁극기", "I", "숫자패드 5", Color.white);
        KeyRow(page, "버스트", "O", "숫자패드 6", Color.white);

        page.Text("잡기: 약공격 + 강공격    가드 대시: 좌/우 + 방어    일시정지: ESC", 30f, FlowUI.Subtle, 90f);
        page.Button("뒤로", onBack);
        return page;
    }

    private static void Label(Button button, string text)
    {
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;
    }

    private static void VolumeRow(MenuPage page, string name, int value, Action<int> save)
    {
        RectTransform row = Row(page, 64f);
        Cell(row, name, 0f, 0.3f, 34f, Color.white);
        TextMeshProUGUI amount = Cell(row, Percent(value), 0.86f, 1f, 34f, Color.white);

        Slider slider = FlowUI.CreateSlider(row, Vector2.zero, GameSettings.VolumeSteps, value, changed =>
        {
            int step = Mathf.RoundToInt(changed);
            save(step);
            amount.text = Percent(step);
        });
        FlowUI.SetAnchors((RectTransform)slider.transform, new Vector2(0.33f, 0f), new Vector2(0.83f, 1f));
        page.Add(slider);
    }

    private static void KeyRow(MenuPage page, string action, string p1, string p2, Color color)
    {
        RectTransform row = Row(page, 52f);
        Cell(row, action, 0f, 0.34f, 32f, color);
        Cell(row, p1, 0.34f, 0.67f, 32f, FlowUI.P1);
        Cell(row, p2, 0.67f, 1f, 32f, FlowUI.P2);
    }

    private static RectTransform Row(MenuPage page, float height)
    {
        RectTransform row = FlowUI.CreateRect("Row", page.Content);
        row.sizeDelta = new Vector2(1000f, height);
        return row;
    }

    private static TextMeshProUGUI Cell(RectTransform row, string content, float from, float to, float size, Color color)
    {
        TextMeshProUGUI text = FlowUI.CreateText(row, content, size, color, Vector2.zero);
        FlowUI.SetAnchors(text.rectTransform, new Vector2(from, 0f), new Vector2(to, 1f));
        return text;
    }

    private static string Percent(int step)
    {
        return (step * 100 / GameSettings.VolumeSteps) + "%";
    }
}
