using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public class ParticleManager : MonoBehaviour
{
    // ====== Enum 기반 VFX 시스템 ======
    // VFXData.key 는 VfxId enum 이름과 동일해야 함 (예: "HitSpark")
    // 소켓은 VfxSocket -> StickmanSocketPaths.ToPath 로 경로 매핑

    [System.Serializable]
    public class VfxDef
    {
        public string key;            // "HitSpark", "Hadouken", "Fire", "Electric"
        public GameObject prefab;     // 파티클 프리팹
        public bool isLoop;           // 유지형(loop)이면 true(Stop 필요 가능)
    }

    public enum VfxId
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
    }

    public enum VfxSocket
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

    public static class StickmanSocketPaths
    {
        public static string ToPath(VfxSocket socket)
        {
            // 스샷 계층 기준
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
    List<VfxDef> VFXData;//리스트로 파티클들 다 받아둠->추후 애니메이션 클립 내에서 뭔 파티클을 가져얼지 결정

    [SerializeField]
    List<Transform> PlayerPosition;//플레이어 좌표

    // 중첩 허용: 같은 키로 여러 개가 생길 수 있으므로 List로 관리
    private readonly Dictionary<VfxKey, List<ParticleAutoDestroy>> spawned = new Dictionary<VfxKey, List<ParticleAutoDestroy>>();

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

    // ======================
    // Public API (Enum)
    // ======================

    // 소켓에 부착(상태/버프/손불꽃/전기 등)
    public void PlayOnSocket(string who, VfxId vfxId, VfxSocket socket, Vector3 localPos, Quaternion localRot)
    {
        string vfxKey = vfxId.ToString();
        string path = StickmanSocketPaths.ToPath(socket);
        PlayOnSocket_Internal(who, vfxKey, path, localPos, localRot);
    }

    // 소켓 VFX 끄기(정책)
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
    public void PlayAtWorld(string who, VfxId vfxId, Vector3 worldPos, Quaternion worldRot)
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

    // 플레이어 전체 종료(라운드 리셋 등에 사용)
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
    // Internal (String)
    // ======================

    private void PlayAtWorld_Internal(string who, string vfxKey, Vector3 worldPos, Quaternion worldRot, bool useKeyTracking, string trackKey)
    {
        GameObject prefab = FindPrefab(vfxKey);
        if (prefab == null) return;

        GameObject go = Instantiate(prefab, worldPos, worldRot);
        ParticleAutoDestroy auto = EnsureAutoDestroy(go);

        // 필요할 때만 추적(Stop 하려면 추적 필요)
        if (useKeyTracking)
        {
            VfxKey key = new VfxKey(who, vfxKey, trackKey ?? "");
            AddToSpawned(key, auto);
        }
    }

    private void PlayOnSocket_Internal(string who, string vfxKey, string socketPath, Vector3 localPos, Quaternion localRot)
    {
        GameObject prefab = FindPrefab(vfxKey);
        if (prefab == null) return;

        Transform root = FindPlayerRoot(who);
        if (root == null) return;

        Transform socket = string.IsNullOrEmpty(socketPath) ? root : root.Find(socketPath);
        if (socket == null) return;

        GameObject child = Instantiate(prefab, socket);
        child.transform.localPosition = localPos;
        child.transform.localRotation = localRot;

        ParticleAutoDestroy auto = EnsureAutoDestroy(child);

        VfxKey key = new VfxKey(who, vfxKey, socketPath ?? "");
        AddToSpawned(key, auto);
    }

    // "이 키로 생성된 것 중 가장 최근 1개만" 제거
    private void StopLast_Internal(string who, string vfxKey, string socketOrTrackKey)
    {
        VfxKey key = new VfxKey(who, vfxKey, socketOrTrackKey ?? "");
        if (!spawned.TryGetValue(key, out List<ParticleAutoDestroy> list) || list == null || list.Count == 0)
            return;

        CleanupNull(list);

        if (list.Count == 0)
        {
            spawned.Remove(key);
            return;
        }

        int lastIndex = list.Count - 1;
        ParticleAutoDestroy auto = list[lastIndex];
        list.RemoveAt(lastIndex);

        if (auto != null)
            auto.RequestStop();

        if (list.Count == 0)
            spawned.Remove(key);
    }

    // "이 키로 생성된 것 전부" 제거
    private void StopAll_Internal(string who, string vfxKey, string socketOrTrackKey)
    {
        VfxKey key = new VfxKey(who, vfxKey, socketOrTrackKey ?? "");
        if (!spawned.TryGetValue(key, out List<ParticleAutoDestroy> list) || list == null)
            return;

        CleanupNull(list);

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                list[i].RequestStop();
        }

        spawned.Remove(key);
    }

    // ======================
    // Helpers
    // ======================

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

    private Transform FindPlayerRoot(string who)
    {
        if (PlayerPosition == null) return null;

        for (int i = 0; i < PlayerPosition.Count; i++)
        {
            if (PlayerPosition[i] != null && PlayerPosition[i].name == who)
                return PlayerPosition[i];
        }
        return null;
    }

    private ParticleAutoDestroy EnsureAutoDestroy(GameObject go)
    {
        ParticleAutoDestroy auto = go.GetComponent<ParticleAutoDestroy>();
        if (auto == null) auto = go.AddComponent<ParticleAutoDestroy>();
        return auto;
    }

    private void AddToSpawned(VfxKey key, ParticleAutoDestroy auto)
    {
        if (!spawned.TryGetValue(key, out List<ParticleAutoDestroy> list) || list == null)
        {
            list = new List<ParticleAutoDestroy>();
            spawned[key] = list;
        }
        list.Add(auto);
    }

    private void CleanupNull(List<ParticleAutoDestroy> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] == null)
                list.RemoveAt(i);
        }
    }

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
}
