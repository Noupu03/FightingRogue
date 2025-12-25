using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public struct PlayerStruct
{
    public Transform transform;
    public Rigidbody2D rb;

    // Status
    public float Hp;

    // Input
    public InputAction up;
    public InputAction left;
    public InputAction down;
    public InputAction right;
    public InputAction jump;

    // State
    public bool isGrounded;
    public bool isJumping;
    public bool isHiting;//히트중 bool
    public bool isControlAble;//contol 가능한 상태인지 bool
    public float jumpTimer;
    

    // Skills
    public Dictionary<SkillKey, Skill> unlockedSkills;//언락된 스킬들 넣는 딕셔너리
}

