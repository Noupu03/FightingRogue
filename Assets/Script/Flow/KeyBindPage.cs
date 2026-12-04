using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 두 플레이어의 키를 바꾸는 화면
public static class KeyBindPage
{
    private const string Hint = "바꿀 칸을 고른 뒤 새 키를 누르세요. 쓰고 있는 키를 고르면 서로 맞바뀝니다. (ESC: 취소)";

    public static MenuPage Create(Transform parent, UnityAction onBack)
    {
        var page = new MenuPage(parent, "KeyBinds", 4f);
        page.Text("키 설정", 60f, Color.white, 84f);

        RectTransform header = CommonPages.Row(page, 40f);
        CommonPages.Cell(header, "동작", 0f, 0.34f, 28f, FlowUI.Subtle);
        CommonPages.Cell(header, "PLAYER 1", 0.34f, 0.67f, 28f, FlowUI.P1);
        CommonPages.Cell(header, "PLAYER 2", 0.67f, 1f, 28f, FlowUI.P2);

        int rows = KeyBindings.Actions.Length;
        var keys = new Button[rows, 2];
        TextMeshProUGUI hint = null;
        KeyCapture capture = page.Content.gameObject.AddComponent<KeyCapture>();

        void Refresh()
        {
            for (int row = 0; row < rows; row++)
            {
                for (int side = 0; side < 2; side++)
                {
                    SetLabel(keys[row, side], KeyBindings.Label(KeyBindings.Maps[side], KeyBindings.Actions[row].action));
                }
            }
            hint.text = Hint;
        }

        for (int row = 0; row < rows; row++)
        {
            RectTransform line = CommonPages.Row(page, 50f);
            CommonPages.Cell(line, KeyBindings.Actions[row].label, 0f, 0.34f, 30f, Color.white);

            for (int side = 0; side < 2; side++)
            {
                int r = row;
                int s = side;
                Button button = FlowUI.CreateButton(line, "", () =>
                {
                    SetLabel(keys[r, s], "키 입력 대기…");
                    capture.Begin(path =>
                    {
                        if (path != null) KeyBindings.Assign(KeyBindings.Maps[s], KeyBindings.Actions[r].action, path);
                        Refresh();
                    });
                }, Vector2.zero);

                var rect = (RectTransform)button.transform;
                float left = 0.35f + 0.33f * side;
                FlowUI.SetAnchors(rect, new Vector2(left, 0f), new Vector2(left + 0.31f, 1f));
                button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 28f;
                keys[row, side] = button;
            }
        }

        hint = page.Text(Hint, 24f, FlowUI.Subtle, 48f);
        Button reset = page.Button("기본값으로", () =>
        {
            KeyBindings.ResetToDefault();
            Refresh();
        });
        Button back = page.Button("뒤로", onBack);
        ((RectTransform)reset.transform).sizeDelta = new Vector2(560f, 60f);
        ((RectTransform)back.transform).sizeDelta = new Vector2(560f, 60f);

        page.Opened = Refresh;
        page.CustomNavigation = () => LinkGrid(keys, reset, back);
        page.DefaultItem = keys[0, 0];
        return page;
    }

    // 위아래는 같은 열, 좌우는 상대 플레이어의 칸으로 옮긴다.
    private static void LinkGrid(Button[,] keys, Button reset, Button back)
    {
        int rows = keys.GetLength(0);
        for (int row = 0; row < rows; row++)
        {
            for (int side = 0; side < 2; side++)
            {
                Link(keys[row, side],
                    row == 0 ? back : keys[row - 1, side],
                    row == rows - 1 ? reset : keys[row + 1, side],
                    keys[row, 1 - side]);
            }
        }
        Link(reset, keys[rows - 1, 0], back, null);
        Link(back, reset, keys[0, 0], null);
    }

    private static void Link(Button button, Selectable up, Selectable down, Selectable side)
    {
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = side;
        navigation.selectOnRight = side;
        button.navigation = navigation;
    }

    private static void SetLabel(Button button, string text)
    {
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;
    }
}
