using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// 일시정지의 기술표: 두 플레이어가 지금 익힌 기술과 커맨드
public static class MoveListPage
{
    public static MenuPage Create(Transform parent, PlayerManager players, UnityAction onBack)
    {
        var page = new MenuPage(parent, "Moves", 10f);
        page.Text("기술표", 60f, Color.white, 84f);

        RectTransform columns = FlowUI.CreateRect("Columns", page.Content);
        columns.sizeDelta = new Vector2(1760f, 720f);
        TextMeshProUGUI first = Column(columns, 0f, 0.49f);
        TextMeshProUGUI second = Column(columns, 0.51f, 1f);

        page.Text($"방향은 좌우를 바꿔 입력해도 됩니다.  {CommandText.Neutral} = 모든 키를 뗌", 26f, FlowUI.Subtle, 44f);
        page.Button("뒤로", onBack);

        page.Opened = () =>
        {
            first.text = Describe(players.GetUnlockedSkills(0), 0);
            second.text = Describe(players.GetUnlockedSkills(1), 1);
        };
        return page;
    }

    private static TextMeshProUGUI Column(RectTransform parent, float left, float right)
    {
        TextMeshProUGUI text = FlowUI.CreateText(parent, "", 30f, Color.white, Vector2.zero);
        FlowUI.SetAnchors(text.rectTransform, new Vector2(left, 0f), new Vector2(right, 1f));
        text.alignment = TextAlignmentOptions.Top;
        text.enableAutoSizing = true;
        text.fontSizeMin = 18f;
        text.fontSizeMax = 30f;
        return text;
    }

    private static string Describe(IReadOnlyList<Skill> skills, int player)
    {
        string color = ColorUtility.ToHtmlStringRGB(player == 0 ? FlowUI.P1 : FlowUI.P2);
        var text = new StringBuilder($"<color=#{color}>PLAYER {player + 1}</color>\n");

        foreach (Skill skill in skills)
        {
            text.Append(skill.Label);
            if (skill.baseSkill != null) text.Append(" (단축)");
            text.Append("   <color=#AAB2C8>").Append(CommandText.Format(skill.command)).Append("</color>\n");
        }
        return text.ToString();
    }
}
