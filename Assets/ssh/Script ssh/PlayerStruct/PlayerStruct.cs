using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class PlayerStruct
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

    //GuardGage
    public int GuardGage; // 최대 1000
    public int guardGageDelayTime; //가드게이지 딜레이 타임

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
    public List<Skill> unlockedSkills { get; set; } //언락된 스킬들 넣는 딕셔너리(리스트로 계획 변경.)

    // ===== Hit / KnockDown State =====
    public int comboHitCount;
    public bool isKnockDown;
    public Collider2D[] hurtBoxes; // 넉다운 중 피격 판정 제거용


    // ===== Wall Jump =====
    public bool wallJumpToken;          // 공중에서 벽 접촉 시 1회 충전
    public int wallDir;                // -1: left wall, +1: right wall, 0: none
    public float wallTokenLockTimer;   // 벽점프 직후 재충전 방지 타이머
    public bool isOnWall;              // 디버그/애니용(원하면 안써도 됨)
                                       // ===== Guard Break =====
    public bool isGuardBroken;        // 가드 브레이크 상태인지
    public float guardBreakTimer;     // 남은 시간(초)

}

