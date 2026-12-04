using System;
using System.Collections.Generic;
using UnityEngine;

// 입력 기록에서 기술 커맨드를 찾아, 지금 나가야 할 기술 하나를 고른다.
public static class CommandMatcher
{
    // 시간 단위는 FixedUpdate 프레임(50Hz)
    public const int StepFrames = 12;       // 커맨드의 다음 단계까지 기다려 주는 시간
    public const int ButtonLeadFrames = 15; // 버튼 바로 앞 방향을 누르고 있어도 되는 시간

    // triggerFrame 이후의 입력으로 끝나는 커맨드 가운데 가장 구체적인 것을 고른다.
    public static Skill Select(IReadOnlyList<Skill> skills, AnimatorStateInfo state, CommandBuffer history,
        int triggerFrame, Predicate<Skill> usable)
    {
        Skill best = null;
        int bestStart = 0;

        for (int i = 0; i < skills.Count; i++)
        {
            Skill skill = skills[i];
            if (skill == null || !skill.CanStartFrom(state) || !usable(skill)) continue;
            if (!TryMatch(skill.command, history, triggerFrame, out int start)) continue;

            if (best == null || Beats(skill, start, best, bestStart))
            {
                best = skill;
                bestStart = start;
            }
        }
        return best;
    }

    // 좌우 어느 쪽으로 입력해도 된다. startFrame 은 커맨드의 첫 단계가 시작된 프레임.
    public static bool TryMatch(IReadOnlyList<InputKey> command, CommandBuffer history, int triggerFrame,
        out int startFrame)
    {
        startFrame = int.MinValue;
        if (command == null || command.Count == 0) return false;

        bool found = false;
        for (int side = 0; side < 2; side++)
        {
            bool mirrored = side == 1;
            for (int i = history.Count - 1; i >= 0 && history[i].Frame >= triggerFrame; i--)
            {
                if (!Satisfies(history[i].Keys, command[command.Count - 1], mirrored)) continue;

                int start = history[i].Frame;
                if (command.Count > 1 && !MatchBefore(command, command.Count - 2, history, i, mirrored, out start))
                    continue;

                found = true;
                startFrame = Mathf.Max(startFrame, start);
                break;
            }
        }
        return found;
    }

    private static bool MatchBefore(IReadOnlyList<InputKey> command, int step, CommandBuffer history, int next,
        bool mirrored, out int start)
    {
        int nextFrame = history[next].Frame;
        int holdLimit = step == command.Count - 2 ? ButtonLeadFrames : StepFrames;

        for (int i = next - 1; i >= 0; i--)
        {
            // 두 단계 사이에 다른 입력이 오래 끼면 그 앞은 볼 필요가 없다.
            if (nextFrame - history[i + 1].Frame > StepFrames) break;
            if (!Satisfies(history[i].Keys, command[step], mirrored)) continue;

            if (step == 0)
            {
                // 첫 단계는 오래 누르고 있다가 넘어가도 된다. (앉은 채로 시작하는 커맨드 등)
                start = history[i].Frame;
                return true;
            }

            if (nextFrame - history[i].Frame > holdLimit) continue;
            if (MatchBefore(command, step - 1, history, i, mirrored, out start)) return true;
        }

        start = 0;
        return false;
    }

    // 요구한 키가 모두 눌려 있으면 맞다(대각선은 두 방향 모두에 해당). 중립은 아무 키도 없어야 한다.
    private static bool Satisfies(InputState held, InputKey step, bool mirrored)
    {
        InputState wanted = mirrored ? InputStates.Mirror(step.keyData) : step.keyData;
        if (wanted == InputState.None) return held == InputState.None;
        return (held & wanted) == wanted;
    }

    // 긴 커맨드 > 마지막에 동시에 누르는 키가 많은 것 > 전체 키가 많은 것 > 더 최근에 시작한 것
    private static bool Beats(Skill a, int aStart, Skill b, int bStart)
    {
        int order = a.command.Count.CompareTo(b.command.Count);
        if (order == 0) order = LastKeys(a).CompareTo(LastKeys(b));
        if (order == 0) order = TotalKeys(a).CompareTo(TotalKeys(b));
        if (order == 0) order = aStart.CompareTo(bStart);
        if (order == 0) order = a.skillCost.CompareTo(b.skillCost);
        if (order == 0) order = string.CompareOrdinal(b.skillName, a.skillName);
        return order > 0;
    }

    private static int LastKeys(Skill skill)
    {
        return InputStates.KeyCount(skill.command[skill.command.Count - 1].keyData);
    }

    private static int TotalKeys(Skill skill)
    {
        int total = 0;
        foreach (InputKey step in skill.command) total += InputStates.KeyCount(step.keyData);
        return total;
    }
}
