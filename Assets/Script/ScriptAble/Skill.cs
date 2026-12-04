using System.Collections.Generic;
using UnityEngine;

// 기술 하나의 데이터
[CreateAssetMenu]
public class Skill : ScriptableObject
{
    [Tooltip("애니메이터 상태 이름과 같아야 한다.")]
    public string skillName;

    [Tooltip("애니메이터가 이 상태 중 하나일 때만 나간다.")]
    [SerializeField] private string[] lastAnime;

    [Tooltip("앞에서부터 차례로 입력한다. 마지막 단계에는 버튼이 있어야 한다.")]
    public List<InputKey> command;

    [Tooltip("상점 미리보기에서 재생하는 클립")]
    public AnimationClip anim;

    public int skillCost;

    [Header("상점·기술표 표시")]
    public string displayName;
    [TextArea] public string description;

    [Tooltip("이 기술을 먼저 익혀야 상점에 나온다.")]
    public Skill requires;

    [Tooltip("커맨드를 줄인 복제본이 가리키는 원본. 원본 에셋에서는 비워 둔다.")]
    public Skill baseSkill;

    public string[] LastAnime => lastAnime;
    public Skill Root => baseSkill != null ? baseSkill : this;
    public string Label => string.IsNullOrEmpty(displayName) ? skillName : displayName;

    public bool UsesUltimate
    {
        get
        {
            if (command == null) return false;
            foreach (InputKey step in command)
            {
                if ((step.keyData & InputState.Ultimate) != 0) return true;
            }
            return false;
        }
    }

    public bool CanStartFrom(AnimatorStateInfo state)
    {
        if (lastAnime == null) return false;
        foreach (string name in lastAnime)
        {
            if (!string.IsNullOrEmpty(name) && state.IsName(name)) return true;
        }
        return false;
    }

    // 두 기술이 같은 상태에서 나갈 수 있는지
    public bool SharesStartState(Skill other)
    {
        if (lastAnime == null || other.lastAnime == null) return false;
        foreach (string name in lastAnime)
        {
            if (System.Array.IndexOf(other.lastAnime, name) >= 0) return true;
        }
        return false;
    }
}
