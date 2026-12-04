using System.Collections.Generic;

// 상점의 "커맨드 단축": 커맨드 앞의 두 단계를 지운다.
public static class CommandReducer
{
    // 4단계와 6단계 커맨드만 줄일 수 있다. 마지막 단계(버튼)는 남는다.
    public static bool TryReduce(IReadOnlyList<InputKey> command, out List<InputKey> reduced)
    {
        reduced = null;
        if (command == null || (command.Count != 4 && command.Count != 6)) return false;
        if ((command[command.Count - 1].keyData & InputStates.Buttons) == 0) return false;

        reduced = new List<InputKey>(command.Count - 2);
        for (int i = 2; i < command.Count; i++) reduced.Add(command[i]);
        return true;
    }

    // 줄인 커맨드가 같은 상황에서 나가는 다른 기술과 똑같아지는지
    public static bool Collides(IReadOnlyList<Skill> owned, Skill target, IReadOnlyList<InputKey> reduced)
    {
        foreach (Skill other in owned)
        {
            if (other == null || other == target || !other.SharesStartState(target)) continue;
            if (SameCommand(other.command, reduced)) return true;
        }
        return false;
    }

    private static bool SameCommand(IReadOnlyList<InputKey> a, IReadOnlyList<InputKey> b)
    {
        if (a == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i].keyData != b[i].keyData) return false;
        }
        return true;
    }
}
