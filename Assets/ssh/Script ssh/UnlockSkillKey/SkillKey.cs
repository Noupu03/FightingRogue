using System;
using UnityEngine;

[Serializable]
public struct SkillKey : IEquatable<SkillKey>
{
    public string state;
    public string input;

    public SkillKey(string state, string input)
    {
        this.state = state;
        this.input = input;
    }

    public bool Equals(SkillKey other)
    {
        return state == other.state && input == other.input;
    }

    public override bool Equals(object obj)
    {
        return obj is SkillKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + (state != null ? state.GetHashCode() : 0);
            hash = (hash * 31) + (input != null ? input.GetHashCode() : 0);
            return hash;
        }
    }

    public override string ToString()
    {
        return $"({state}, {input})";
    }
}
