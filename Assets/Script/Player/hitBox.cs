using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

// 공격 판정. 상대의 HurtBox 에 닿으면 PlayerManager 에 알리고 타격 연출을 낸다.
public class hitBox : MonoBehaviour
{
    // 아래 값들은 공격 애니메이션 클립이 바꾼다. 이름을 바꾸면 클립과의 연결이 끊긴다.
    public int Damage;
    public int guard_Damage;    // 클립에는 값이 있지만 지금 판정은 아래 배율을 쓴다.
    public int guard_stiffness; // 위와 같음
    public int hit_stiffness;   // 위와 같음
    public bool isKnockDownSkill;
    public bool isUltimateSkill;
    public string whoattack = "null"; // 발사체를 쏜 플레이어 이름

    [Header("Damage 의 몇 배를 경직·넉백으로 쓸지")]
    public float stiffnessScaleFromDamage = 0.3f;
    public float knockbackScaleFromDamage = 0.3f;

    [Header("가드했을 때")]
    public float Guard_Damage_Scale = 0.1f;
    public float Guard_Stiff_Scale = 0.6f;

    [Header("넉다운 방향 배율")]
    public float KnockDownYscale = 0.5f;
    public float KnockDownXscale = 1f;

    [Header("타격 이펙트 최소 간격(초)")]
    [SerializeField] private float hitSparkMinInterval = 0.02f;

    private const float HitStopTimeScale = 0.1f;

    private static readonly Dictionary<int, float> lastSparkTime = new Dictionary<int, float>();
    private static CinemachineImpulseSource impulse;

    private ProjectileObject projectile;
    private Collider2D area;

    public bool IsProjectile => projectile != null;

    private void Awake()
    {
        projectile = GetComponent<ProjectileObject>();
        area = GetComponent<Collider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Transform victimRoot = other.transform.parent;
        PlayerManager players = PlayerManager.Current;
        if (victimRoot == null || players == null) return;

        int victim = players.IndexOf(victimRoot.name);
        if (victim < 0) return;

        int attacker = players.IndexOf(IsProjectile ? whoattack : transform.root.name);
        if (attacker == victim) return;

        // 넉백 방향: 발사체는 날아가는 방향, 몸으로 때리면 공격자가 보는 방향
        float direction = IsProjectile ? projectile.Direction : players.GetFacing(attacker);

        if (!players.HandleHitboxCollision(this, victim, attacker, direction)) return;

        ShakeCamera();
        SpawnSpark(attacker, victim, other);
        TimeStopManager.Current?.StartHitStop(Damage, HitStopTimeScale);
    }

    private void ShakeCamera()
    {
        if (impulse == null) impulse = FindAnyObjectByType<CinemachineImpulseSource>();
        if (impulse == null) return;

        Vector3 jolt = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
        impulse.GenerateImpulse(jolt * Damage * 0.01f);
    }

    private void SpawnSpark(int attacker, int victim, Collider2D hurt)
    {
        ParticleManager particles = ParticleManager.Current;
        if (particles == null || area == null || attacker < 0) return;

        int pair = (attacker << 8) | victim;
        if (lastSparkTime.TryGetValue(pair, out float last) && Time.time - last < hitSparkMinInterval) return;
        lastSparkTime[pair] = Time.time;

        particles.PlayAtCollision(KeyBindings.Maps[attacker], ParticleManager.VfxId.HitSpark, area, hurt);
    }
}
