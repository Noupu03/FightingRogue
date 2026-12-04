using System;
using System.Collections.Generic;
using UnityEngine;

// 익힌 기술과 커맨드 단축
public partial class PlayerManager
{
    private static readonly Skill[] NoSkills = new Skill[0];

    public IReadOnlyList<Skill> GetUnlockedSkills(int index)
    {
        return IsValidIndex(index) ? players[index].skills : (IReadOnlyList<Skill>)NoSkills;
    }

    // 원본이든 줄인 복제본이든 같은 기술로 본다.
    public bool OwnsSkill(int index, Skill skill)
    {
        if (!IsValidIndex(index) || skill == null) return false;
        return players[index].skills.Exists(owned => owned.Root == skill.Root);
    }

    public bool UnlockSkill(int index, Skill skill)
    {
        if (!IsValidIndex(index) || skill == null || OwnsSkill(index, skill)) return false;
        players[index].skills.Add(skill);
        return true;
    }

    public bool CanAfford(int index, Skill skill)
    {
        return !skill.UsesUltimate || GetUltimateGauge(index) >= MaxGauge;
    }

    public bool IsDefaultSkill(Skill skill)
    {
        return Array.IndexOf(DefaultSkills, skill.Root) >= 0;
    }

    // 커맨드를 줄일 수 있는 기술 (기본 기술 제외)
    public List<Skill> GetReducibleSkillsForShop(int index)
    {
        var result = new List<Skill>();
        foreach (Skill skill in GetUnlockedSkills(index))
        {
            if (TryPreviewReduce(index, skill, out _)) result.Add(skill);
        }
        return result;
    }

    public bool TryPreviewReduce(int index, Skill skill, out List<InputKey> reduced)
    {
        reduced = null;
        if (!IsValidIndex(index) || skill == null || IsDefaultSkill(skill)) return false;
        if (!CommandReducer.TryReduce(skill.command, out reduced)) return false;
        return !CommandReducer.Collides(players[index].skills, skill, reduced);
    }

    public bool ApplyReduceCommand(int index, Skill target)
    {
        if (!TryPreviewReduce(index, target, out List<InputKey> reduced)) return false;

        List<Skill> owned = players[index].skills;
        int position = owned.IndexOf(target);
        if (position < 0) return false;

        // 에셋을 바꾸지 않도록 복제본의 커맨드를 줄인다.
        Skill clone = ScriptableObject.Instantiate(target);
        clone.name = target.name;
        clone.baseSkill = target.Root;
        clone.command = reduced;
        owned[position] = clone;
        return true;
    }
}
