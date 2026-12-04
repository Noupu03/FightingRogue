using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// 두 플레이어를 만들고 대전 상태를 관리한다.
// 기능별로 PlayerManager.*.cs 에 나뉘어 있다: Movement, Combat, Guard, Throw, Resources, Skills
public partial class PlayerManager : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private Vector3 p1SpawnPos = new Vector3(-5f, 0f, 0f);
    [SerializeField] private Vector3 p2SpawnPos = new Vector3(5f, 0f, 0f);
    [SerializeField] private Skill[] DefaultSkills;
    public CinemachineTargetGroup targetGroup;

    private readonly List<PlayerState> players = new List<PlayerState>(2);

    private bool shopLocked;
    private bool menuLocked;  // 일시정지·결과 화면
    private bool roundLocked; // 라운드 시작·종료 연출

    public static PlayerManager Current { get; private set; }

    // (공격한 쪽, 연속 타수, 넉다운으로 끝나는 타격인지)
    public event Action<int, int, bool> ComboChanged;
    public event Action<int> ComboEnded;

    private void Awake()
    {
        Current = this;

        KeyBindings.Apply(playerInput.actions);
        KeyBindings.Changed += ApplyKeyBindings;

        players.Add(CreatePlayer(0, p1SpawnPos));
        players.Add(CreatePlayer(1, p2SpawnPos));
    }

    private void OnDestroy()
    {
        KeyBindings.Changed -= ApplyKeyBindings;
        if (Current == this) Current = null;
    }

    private void ApplyKeyBindings()
    {
        KeyBindings.Apply(playerInput.actions);
    }

    private void Update()
    {
        if (shopLocked || menuLocked) return;

        foreach (PlayerState player in players)
        {
            UpdateMovement(player);
            TickGuardBreak(player);
        }
    }

    private void FixedUpdate()
    {
        foreach (PlayerState player in players)
        {
            RecoverGuard(player);
            CheckThrow(player);
        }
    }

    private PlayerState CreatePlayer(int index, Vector3 position)
    {
        string playerName = KeyBindings.Maps[index];

        GameObject body = Instantiate(playerPrefab, position, Quaternion.identity);
        body.name = playerName;
        targetGroup.AddMember(body.transform, 1f, 3f);

        GroundChecker ground = body.GetComponent<GroundChecker>();
        ground.manager = this;
        ground.playerIndex = index;

        PaintPlayer(body, index);

        InputActionMap map = playerInput.actions.FindActionMap(playerName);
        map.Enable();

        var player = new PlayerState
        {
            index = index,
            transform = body.transform,
            rb = body.GetComponent<Rigidbody2D>(),
            animator = body.GetComponent<Animator>(),
            input = body.GetComponent<InputManager>(),
            up = map.FindAction("Up"),
            down = map.FindAction("Down"),
            left = map.FindAction("Left"),
            right = map.FindAction("Right"),
            jump = map.FindAction("Jump"),
            hp = 1000f,
            hurtBoxes = FindHurtBoxes(body)
        };
        player.skills.AddRange(DefaultSkills);
        player.input.Bind(this, index, map);
        return player;
    }

    private static void PaintPlayer(GameObject body, int index)
    {
        RendererColorSetManager colors = body.GetComponentInChildren<RendererColorSetManager>(true);
        if (colors == null) return;

        // P1 = 주황, P2 = 하늘색. C 는 잔상 색.
        Color main = index == 0 ? new Color(1f, 0.5f, 0f) : new Color(0f, 0.5f, 1f);
        Color trail = index == 0 ? new Color(1f, 0.7f, 0.2f) : new Color(0.2f, 0.7f, 1f);

        colors.A.color = main;
        colors.B.color = main;
        colors.C.startColor = trail;
        colors.C.endColor = new Color(trail.r, trail.g, trail.b, 100f / 255f);
        colors.ApplyAll();
    }

    private static Collider2D[] FindHurtBoxes(GameObject body)
    {
        int layer = LayerMask.NameToLayer("HurtBox");
        var found = new List<Collider2D>();
        foreach (Collider2D box in body.GetComponentsInChildren<Collider2D>(true))
        {
            if (box.gameObject.layer == layer) found.Add(box);
        }
        return found.ToArray();
    }

    // ===== 조회 =====

    public bool IsValidIndex(int index)
    {
        return index >= 0 && index < players.Count;
    }

    public int IndexOf(string playerName)
    {
        return Array.IndexOf(KeyBindings.Maps, playerName);
    }

    public Transform GetTransform(int index)
    {
        return IsValidIndex(index) ? players[index].transform : null;
    }

    public float GetFacing(int index)
    {
        return IsValidIndex(index) ? players[index].Facing : 1f;
    }

    public bool CanControl(int index)
    {
        return IsValidIndex(index) && players[index].CanControl;
    }

    public void SetGrounded(int index, bool grounded)
    {
        if (IsValidIndex(index)) players[index].isGrounded = grounded;
    }

    private PlayerState Opponent(PlayerState player)
    {
        return players[1 - player.index];
    }

    // ===== 잠금 =====

    public void SetShopLock(bool locked)
    {
        shopLocked = locked;
        ApplyInputLock();

        if (!locked) return;
        foreach (PlayerState player in players)
        {
            player.rb.linearVelocity = Vector2.zero;
            player.rb.angularVelocity = 0f;
        }
    }

    // 일시정지·결과 화면. 속도는 건드리지 않는다.
    public void SetMenuLock(bool locked)
    {
        menuLocked = locked;
        ApplyInputLock();
    }

    // 라운드 시작·종료 연출. 물리와 동작은 계속되고 입력만 받지 않는다.
    public void SetRoundLock(bool locked)
    {
        roundLocked = locked;
        ApplyInputLock();
    }

    private void ApplyInputLock()
    {
        foreach (PlayerState player in players)
        {
            player.input.SetLock(shopLocked || menuLocked, roundLocked);
        }
    }

    // ===== 라운드 초기화 =====

    public void ResetPlayersForNewRound(float maxHp)
    {
        // 지난 라운드의 피격·넉다운·잡기 루틴과 발사체가 넘어오지 않게 한다.
        StopAllCoroutines();
        foreach (ProjectileObject projectile in FindObjectsByType<ProjectileObject>(FindObjectsSortMode.None))
        {
            Destroy(projectile.gameObject);
        }

        ResetPlayer(players[0], p1SpawnPos, maxHp);
        ResetPlayer(players[1], p2SpawnPos, maxHp);

        ComboEnded?.Invoke(0);
        ComboEnded?.Invoke(1);
    }

    private void ResetPlayer(PlayerState player, Vector3 position, float maxHp)
    {
        player.reaction = Reaction.None;
        player.reactionRoutine = null;
        player.guardBreakTimer = 0f;
        player.comboHits = 0;
        player.SetHurtBoxes(true);

        player.transform.position = position;
        player.rb.linearVelocity = Vector2.zero;
        player.rb.angularVelocity = 0f;

        player.hp = maxHp;
        player.ultimateGauge = 0;
        player.guardGauge = MaxGauge;
        player.guardRegenDelay = 0;

        player.isGrounded = false;
        player.wasGrounded = false;
        player.isJumping = false;
        player.jumpTimer = 0f;
        player.wallJumpToken = false;
        player.wallDirection = 0;
        player.wallTokenLock = 0f;
        player.wallBoostTimer = 0f;

        player.animator.Rebind();
        player.animator.Update(0f);
        player.input.ResetForRound();

        // 서로 마주 보고 시작한다.
        player.Face(player.index == 0 ? 1f : -1f);
    }
}
