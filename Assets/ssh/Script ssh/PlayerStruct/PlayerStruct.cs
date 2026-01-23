using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public struct PlayerStruct
{
    //Name kubonhun add
    public string name;

    public Transform transform;
    public Rigidbody2D rb;
    public Animator animator;

    // Status
    public float Hp;
    public int cost; // 상점 코스트

    // Ultimate
    public int UltimateGauge; // 최대 100

    // Input
    public InputAction up;
    public InputAction left;
    public InputAction down;
    public InputAction right;
    public InputAction jump;
    public InputAction weekAttack;
    public InputAction shield;
    public InputAction strongAttack;
    public InputAction ultimate;
    public InputAction burst;

    // State
    public bool isGrounded;
    public bool isJumping;
    public bool isHiting;//히트중 bool
    public bool isControlAble;//contol 가능한 상태인지 bool
    public float animElapsedTime;//애니메이션 재생 후 몇초 지났는지
    public float jumpTimer;
    public bool isCrouching;//crouch 중인지
    public bool wasGrounded;//이전 프레임에 땅에 있었는지.(점프 트리거 초기화용)


    // Skills
    public List<Skill> unlockedSkills {  get;set; } //언락된 스킬들 넣는 딕셔너리(리스트로 계획 변경.)

    // ===== Hit / KnockDown State =====
    public int comboHitCount;
    public bool isKnockDown;
    public Collider2D[] hurtBoxes; // 넉다운 중 피격 판정 제거용

    // 플레이어별 스킬 커맨드 오버라이드(에셋 직접 수정 방지)
    public Dictionary<Skill, List<InputKey>> commandOverrides;

}

