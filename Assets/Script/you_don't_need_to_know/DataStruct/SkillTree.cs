using System.Collections.Generic;
using UnityEngine;

    public class CommandNode
{
    public string treeName;
    public int delay;
    public List<CommandNode> children = new List<CommandNode>();
    public string skillName; // 커맨드 완성 시 발동할 기술 이름 (없으면 null)
}