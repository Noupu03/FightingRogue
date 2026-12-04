using System.Collections.Generic;
using System.Text;

// 커맨드를 화면에 보여 줄 글자로 바꾼다. 방향은 오른쪽을 앞으로 본 표기다.
public static class CommandText
{
    public const string Neutral = "○";

    public static string Format(IReadOnlyList<InputKey> command)
    {
        if (command == null || command.Count == 0) return "";

        var text = new StringBuilder();
        for (int i = 0; i < command.Count; i++)
        {
            if (i > 0) text.Append(' ');
            text.Append(Step(command[i].keyData));
        }
        return text.ToString();
    }

    private static string Step(InputState keys)
    {
        if (keys == InputState.None) return Neutral;

        var parts = new List<string>();
        string arrow = Arrow(keys);
        if (arrow != null) parts.Add(arrow);
        if ((keys & InputState.Jump) != 0) parts.Add("점프");
        if ((keys & InputState.weekAttack) != 0) parts.Add("약");
        if ((keys & InputState.StrongAttack) != 0) parts.Add("강");
        if ((keys & InputState.Shield) != 0) parts.Add("방어");
        if ((keys & InputState.Ultimate) != 0) parts.Add("궁");
        if ((keys & InputState.Burst) != 0) parts.Add("버스트");
        return string.Join("+", parts);
    }

    private static string Arrow(InputState keys)
    {
        bool up = (keys & InputState.Up) != 0;
        bool down = (keys & InputState.Down) != 0;
        bool left = (keys & InputState.Left) != 0;
        bool right = (keys & InputState.Right) != 0;

        if (up) return left ? "↖" : right ? "↗" : "↑";
        if (down) return left ? "↙" : right ? "↘" : "↓";
        if (left) return "←";
        if (right) return "→";
        return null;
    }
}
