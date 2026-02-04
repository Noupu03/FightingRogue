using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public class ParticleManager : MonoBehaviour
{
    // ====== Enum 기반 VFX 시스템 ======
    // VFXData.key 는 VfxId enum 이름과 동일해야 함 (예: "HitSpark")
    // 소켓은 VfxSocket -> StickmanSocketPaths.ToPath 로 경로 매핑

    #region 정의 및 선언
    [System.Serializable]
    private class VfxDef
    {
        public string key;            // "HitSpark", "Hadouken", "Fire", "Electric"
        public GameObject prefab;     // 파티클 프리팹
        public bool isLoop;           // 유지형(loop)이면 true(Stop 필요 가능)
    }

    public enum VfxId//이펙트에 쓸 ID
    {
        None = 0,
        Burst = 1,
        Cricle = 2,
        Dust = 3,
        Electric = 4,
        Fire = 5,
        Grab = 6,
        Guard = 7,
        Hadouken = 8,
        HitSpark = 9,
        FireOra = 10,
        DarkTrail = 11,
        Impact=12,
        SkillUse=13,
        Wind=14,
        GuardBreak=15,
    }

    public enum VfxSocket//스틱맨 자식 부위에 쓸 소켓 ID
    {
        Root = 0,
        Head = 1,
        LeftHand = 2,
        RightHand = 3,
        LeftFoot = 4,
        RightFoot = 5,
        SpineTopAnchor = 6,
        SpineBottomAnchor = 7,
    }

    public enum VfxStopPolicy
    {
        StopLast = 0,
        StopAll = 1,
    }

    private static class StickmanSocketPaths
    {
        public static string ToPath(VfxSocket socket)//계층 경로 지정
        {
            switch (socket)
            {
                case VfxSocket.Root: return "";
                case VfxSocket.Head: return "Head";
                case VfxSocket.LeftHand: return "Target/LeftHandTarget";
                case VfxSocket.RightHand: return "Target/RightHandTarget";
                case VfxSocket.LeftFoot: return "Target/LeftFootTarget";
                case VfxSocket.RightFoot: return "Target/RightFootTarget";
                case VfxSocket.SpineTopAnchor: return "Anchor/SpineTopAnchor";
                case VfxSocket.SpineBottomAnchor: return "Anchor/SpineBottomAnchor";
            }
            return "";
        }
    }

    [SerializeField]
    List<VfxDef> VFXData;//리스트로 파티클들 다 받아둠->추후 애니메이션 클립 내에서 뭔 파티클을 가져올지 결정

    [SerializeField]
    List<Transform> PlayerPosition;//플레이어 좌표

	// 중첩 허용: 같은 키로 여러 개가 생길 수 있으므로 List로 관리
	private readonly Dictionary<VfxKey, List<ParticleAutoDestroy>> spawned = new Dictionary<VfxKey, List<ParticleAutoDestroy>>();
    #endregion

    // who(문자열)로 루트를 빠르게 찾기 위한 캐시
    private readonly Dictionary<string, Transform> whoToRoot = new Dictionary<string, Transform>();


    #region 유니티 라이프사이클
    private void Start()
    {
        // 리스트 방어
        if (PlayerPosition == null) PlayerPosition = new List<Transform>();
        PlayerPosition.Clear();

        // 스틱맨 좌표 가져오는거.
        StickmanPBDRig[] rigs = FindObjectsByType<StickmanPBDRig>(FindObjectsSortMode.None);
        for (int i = 0; i < rigs.Length; i++)
            PlayerPosition.Add(rigs[i].transform);//위치
    }
	#endregion

	#region 외부
	// ======================
	// Public API (Enum)외부에서 사용하는 외부 api
	// ======================

	// 소켓에 부착(상태/버프/손불꽃/전기 등)
	public void PlayOnSocket(string who, VfxId vfxId, VfxSocket socket, Vector3 localPos, Quaternion localRot)
    {
        string vfxKey = vfxId.ToString();
        string path = StickmanSocketPaths.ToPath(socket);
        PlayOnSocket_Internal(who, vfxKey, path, localPos, localRot);
    }

    // 소켓 VFX 끄기(policy)
    public void StopOnSocket(string who, VfxId vfxId, VfxSocket socket, VfxStopPolicy policy)
    {
        string vfxKey = vfxId.ToString();
        string path = StickmanSocketPaths.ToPath(socket);

        if (policy == VfxStopPolicy.StopAll)
            StopAll_Internal(who, vfxKey, path);
        else
            StopLast_Internal(who, vfxKey, path);
    }

    // 투사체를 소켓 위치에서 월드 스폰
    public void SpawnProjectileFromSocket(string who, VfxId vfxId, Transform root, VfxSocket socket)
    {
        if (root == null) return;

        string path = StickmanSocketPaths.ToPath(socket);
        Transform t = string.IsNullOrEmpty(path) ? root : root.Find(path);
        if (t == null) return;

        string vfxKey = vfxId.ToString();

        PlayAtWorld_Internal(who, vfxKey, t.position, t.rotation, false, "");
    }

    // 월드 좌표 스폰(충돌 위치, 투사체 위치 등)
    private void PlayAtWorld(string who, VfxId vfxId, Vector3 worldPos, Quaternion worldRot)
    {
        string vfxKey = vfxId.ToString();
        PlayAtWorld_Internal(who, vfxKey, worldPos, worldRot, false, "");
    }

    // 콜라이더 충돌 위치 VFX
    public void PlayAtCollision(string attackerWho, VfxId vfxId, Collider2D hit, Collider2D hurt, float z = 0f)
    {
        if (hit == null || hurt == null) return;

        Vector2 point = hurt.ClosestPoint(hit.bounds.center);
        Vector3 pos = new Vector3(point.x, point.y, z);

        PlayAtWorld(attackerWho, vfxId, pos, Quaternion.identity);
    }

    // 플레이어 전체 vfx 종료(라운드 리셋 등에 사용)
    public void StopAllForPlayer(string who)
    {
        List<VfxKey> keys = spawned.Keys.ToList();
        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i].who != (who ?? ""))
                continue;

            if (spawned.TryGetValue(keys[i], out List<ParticleAutoDestroy> list) && list != null)
            {
                CleanupNull(list);
                for (int j = 0; j < list.Count; j++)
                    if (list[j] != null) list[j].RequestStop();
            }
            spawned.Remove(keys[i]);
        }
    }

    // ======================
    // Public API (Register)
    // ======================

    // 상점 미리보기 스틱맨 같은 "씬에 따로 있는 대상"도 who로 찾게 등록
    public void RegisterWhoRoot(string who, Transform root)
    {
        if (string.IsNullOrEmpty(who)) return;
        if (root == null) return;

        whoToRoot[who] = root;
    }

    // 필요하면 등록 해제도 제공
    public void UnregisterWhoRoot(string who, Transform root = null)
    {
        if (string.IsNullOrEmpty(who)) return;

        if (root == null)
        {
            whoToRoot.Remove(who);
            return;
        }

        if (whoToRoot.TryGetValue(who, out Transform current) && current == root)
            whoToRoot.Remove(who);
    }

    // ======================
    // Emergency / State Reset
    // ======================

    public void ClearAllVFX(string who)
    {
        // 특정 플레이어의 모든 VFX 강제 종료
        List<VfxKey> removeKeys = new List<VfxKey>();

        foreach (var pair in spawned)
        {
            if (pair.Key.who == who)
            {
                var list = pair.Value;
                if (list == null) continue;

                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                        list[i].RequestStop();
                }

                removeKeys.Add(pair.Key);
            }
        }

        // 딕셔너리 정리
        for (int i = 0; i < removeKeys.Count; i++)
            spawned.Remove(removeKeys[i]);
    }

    #endregion

    #region 내부
    // Internal (String)
    // 이 영역은 "외부(API)"가 아닌 내부 구현부
    // enum → string 변환된 뒤 실제로 VFX를 생성/제거하는 핵심 로직들


    /// 월드 좌표에 VFX를 생성한다.
    /// (충돌 위치, 투사체 위치 등 "본에 붙지 않는" VFX용)

    private void PlayAtWorld_Internal(//월드에서 실행하는 내부 변수들
        string who,                 // 누가 생성했는지(P1, P2 등)
        string vfxKey,              // VFX 이름(key) - VFXData에서 찾음
        Vector3 worldPos,            // 월드 좌표
        Quaternion worldRot,         // 월드 회전
        bool useKeyTracking,         // 이후 Stop을 위해 추적할지 여부
        string trackKey              // 추적용 서브 키(보통 소켓 이름)
    )
    {
        // VFXData에서 해당 key에 맞는 프리팹 찾기
        GameObject prefab = FindPrefab(vfxKey);
        if (prefab == null) return; // 없으면 아무것도 안 함

        GameObject go = Instantiate(prefab, worldPos, worldRot);

        // ===== 방향 적용(플레이어 플립 연동) =====
        ApplyFacingToVfxInstance(who, go);

        // 파티클이 스스로 "다 꺼지면 Destroy"하도록 스크립트 보장
        ParticleAutoDestroy auto = EnsureAutoDestroy(go);


        // 이 VFX를 나중에 Stop 해야 하는 경우만 추적
        // (히트 스파크 같은 1회성은 굳이 추적 안 함)
        if (useKeyTracking)
        {
            // "누가 / 어떤 VFX / 어느 슬롯" 기준으로 키 생성
            VfxKey key = new VfxKey(who, vfxKey, trackKey ?? "");

            // spawned 딕셔너리에 등록
            AddToSpawned(key, auto);
        }
    }

    /// 특정 플레이어의 특정 소켓(본)에 VFX를 붙여서 생성한다.
    /// (Fire, Electric, Grab, 손/발 트레일 등)
    private void PlayOnSocket_Internal(
    string who,                 // 플레이어 이름(P1, P2)
    string vfxKey,              // VFX 이름
    string socketPath,           // "Target/LeftFootTarget" 같은 경로
    Vector3 localPos,            // 소켓 기준 로컬 위치
    Quaternion localRot          // 소켓 기준 로컬 회전
)
    {
        // 프리팹 찾기
        GameObject prefab = FindPrefab(vfxKey);
        if (prefab == null) return;

        // 플레이어 루트 Transform 찾기
        Transform root = FindPlayerRoot(who);
        if (root == null) return;

        // 소켓 경로가 비어있으면 루트에 붙이고,
        // 아니면 루트 기준으로 Find
        Transform socket = string.IsNullOrEmpty(socketPath)
            ? root
            : root.Find(socketPath);

        if (socket == null) return;

        GameObject child = Instantiate(prefab, socket);

        // 소켓 기준 위치/회전 적용
        child.transform.localPosition = localPos;
        child.transform.localRotation = localRot;

        // ===== 방향 적용(플레이어 플립 연동) =====
        // 소켓 밑에 붙는 VFX도 동일하게 처리
        ApplyFacingToVfxInstance(who, child);

        // 자동 종료 스크립트 보장
        ParticleAutoDestroy auto = EnsureAutoDestroy(child);


        // 이 VFX는 "상태형"일 가능성이 높으므로 무조건 추적
        VfxKey key = new VfxKey(who, vfxKey, socketPath ?? "");
        AddToSpawned(key, auto);
    }

    /// 같은 키(who + vfx + slot)로 생성된 것 중
    /// "가장 최근에 생성된 VFX 하나만" 종료한다.
    /// (중첩 히트스파크, 트레일 일부 종료 등)
    private void StopLast_Internal(
        string who,
        string vfxKey,
        string socketOrTrackKey
    )
    {
        // 키 생성
        VfxKey key = new VfxKey(who, vfxKey, socketOrTrackKey ?? "");

        // 해당 키로 생성된 리스트가 없으면 종료
        if (!spawned.TryGetValue(key, out List<ParticleAutoDestroy> list)
            || list == null
            || list.Count == 0)
            return;

        // 이미 Destroy된(null처럼 보이는) 항목 정리
        CleanupNull(list);

        // 정리 후 비어 있으면 딕셔너리에서도 제거
        if (list.Count == 0)
        {
            spawned.Remove(key);
            return;
        }

        // 가장 마지막에 생성된 VFX 선택
        int lastIndex = list.Count - 1;
        ParticleAutoDestroy auto = list[lastIndex];

        // 리스트에서 제거
        list.RemoveAt(lastIndex);

        // 실제 파티클 종료 요청
        if (auto != null)
            auto.RequestStop();

        // 더 이상 남은 게 없으면 키 제거
        if (list.Count == 0)
            spawned.Remove(key);
    }

    /// 같은 키(who + vfx + slot)로 생성된 VFX를
    /// "전부 종료"한다.
    /// (Fire, Electric 같은 상태형 VFX 종료용)
    private void StopAll_Internal(
        string who,
        string vfxKey,
        string socketOrTrackKey
    )
    {
        VfxKey key = new VfxKey(who, vfxKey, socketOrTrackKey ?? "");

        // 해당 키가 없으면 아무것도 안 함
        if (!spawned.TryGetValue(key, out List<ParticleAutoDestroy> list)
            || list == null)
            return;

        // null 정리
        CleanupNull(list);

        // 남아있는 모든 VFX에 종료 요청
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                list[i].RequestStop();
        }

        // 딕셔너리에서 키 제거
        spawned.Remove(key);
    }
    // ===== 방향 처리(플레이어 플립 연동) =====
    // 플레이어 루트(localScale.x) 부호를 보고 좌/우 판정
    private bool IsFacingLeft(string who)
    {
        Transform root = FindPlayerRoot(who);
        if (root == null) return false;

        return root.localScale.x < 0f;
    }

    // 월드/로컬 스폰된 VFX 인스턴스에 "방향"을 적용
    // 1) 회전(Y 180) : emitter 방향까지 뒤집기 목적
    // 2) ParticleSystemRenderer.flip : simulation space 섞여 있어도 렌더만 안전하게 미러링
    private void ApplyFacingToVfxInstance(string who, GameObject go)
    {
        if (go == null) return;

        bool facingLeft = IsFacingLeft(who);

        // (A) 렌더링 뒤집기: 시뮬레이션과 무관, 가장 안전
        ParticleSystemRenderer[] renderers = go.GetComponentsInChildren<ParticleSystemRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            // flip: (1,0,0) 이면 X 미러링
            renderers[i].flip = facingLeft ? new Vector3(1f, 0f, 0f) : Vector3.zero;
        }

        // (B) 트랜스폼 회전: 방향성(발사/분사)을 바꿔야 하는 VFX용
        // 주의: 이미 원하는 worldRot/localRot이 들어온 상태라면 "추가로" Y만 뒤집는다.
        if (facingLeft)
        {
            Vector3 flipVector = new Vector3(-1, 1, 1);
            go.transform.localScale = flipVector;

            for (int i = 0; i < go.transform.childCount; i++)
            {
                go.transform.transform.transform.transform.transform.transform.GetChild(i).localScale = flipVector;
            }
        }
    }

    #endregion

    #region 기타 기능
    // Helpers

    /// VFXData 리스트에서 key에 맞는 프리팹을 찾는다.
    private GameObject FindPrefab(string vfxKey)
    {
        if (VFXData == null) return null;

        for (int i = 0; i < VFXData.Count; i++)
        {
            if (VFXData[i] == null) continue;

            if (VFXData[i].key == vfxKey)
                return VFXData[i].prefab;
        }
        return null;
    }
    /// PlayerPosition 리스트에서 플레이어 루트 Transform 찾기
    /// PlayerPosition 리스트에서 플레이어 루트 Transform 찾기
    private Transform FindPlayerRoot(string who)
    {
        if (string.IsNullOrEmpty(who)) return null;

        // 1) 등록 캐시 우선
        if (whoToRoot.TryGetValue(who, out Transform cached) && cached != null)
            return cached;

        // 2) 기존 리스트 탐색(P1/P2)
        if (PlayerPosition != null)
        {
            for (int i = 0; i < PlayerPosition.Count; i++)
            {
                if (PlayerPosition[i] != null && PlayerPosition[i].name == who)
                    return PlayerPosition[i];
            }
        }

        // 3) 폴백: 씬에서 이름으로 찾기(Preview용)
        // 등록이 누락돼도 "Preview" 오브젝트가 씬에 있으면 잡히게 한다.
        GameObject go = GameObject.Find(who);
        if (go != null)
        {
            Transform t = go.transform;
            whoToRoot[who] = t; // 찾았으면 캐시에 넣기
            return t;
        }

        return null;
    }



    /// GameObject에 ParticleAutoDestroy가 없으면 추가
    private ParticleAutoDestroy EnsureAutoDestroy(GameObject go)
    {
        ParticleAutoDestroy auto = go.GetComponent<ParticleAutoDestroy>();
        if (auto == null)
            auto = go.AddComponent<ParticleAutoDestroy>();
        return auto;
    }

    /// spawned 딕셔너리에 VFX 인스턴스 등록
    /// (중첩 허용 구조)
    private void AddToSpawned(VfxKey key, ParticleAutoDestroy auto)
    {
        if (!spawned.TryGetValue(key, out List<ParticleAutoDestroy> list)
            || list == null)
        {
            list = new List<ParticleAutoDestroy>();
            spawned[key] = list;
        }
        list.Add(auto);
    }

    /// Unity에서 Destroy된 오브젝트는 null처럼 보이므로
    /// 리스트에서 제거해주는 정리 함수
    private void CleanupNull(List<ParticleAutoDestroy> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] == null)
                list.RemoveAt(i);
        }
    }

    /// VFX 인스턴스를 식별하기 위한 키 구조체
    /// who  : 누가 만들었는지 (P1, P2)
    /// vfx  : 어떤 VFX인지 ("Fire", "HitSpark")
    /// slot : 어느 소켓/트랙인지
    private readonly struct VfxKey
    {
        public readonly string who;
        public readonly string vfx;
        public readonly string slot;

        public VfxKey(string who, string vfx, string slot)
        {
            this.who = who ?? "";
            this.vfx = vfx ?? "";
            this.slot = slot ?? "";
        }
    }
    // ======================
    // Facing Helpers
    // ======================

    // 플레이어 방향(로컬스케일 x 부호) 가져오기
    private float GetFacingSign(Transform playerRoot)
    {
        if (playerRoot == null) return 1f;

        float x = playerRoot.localScale.x;
        if (x == 0f) return 1f;

        return Mathf.Sign(x);
    }

    // target의 localScale.x를 "플레이어 방향 sign"에 맞춰 강제
    // prefab이 이미 음수 스케일을 갖고 있어도, 절댓값 기준으로 재정렬해서 안정적으로 맞춘다.
    private void ApplyFacingToTransform(Transform target, float facingSign)
    {
        if (target == null) return;

        Vector3 s = target.localScale;
        float absX = Mathf.Abs(s.x);

        if (absX <= 0f)
            absX = 1f;

        s.x = absX * (facingSign >= 0f ? 1f : -1f);
        target.localScale = s;
    }
    #endregion
}