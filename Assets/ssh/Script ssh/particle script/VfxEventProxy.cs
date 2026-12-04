// VfxEventProxy.cs////스틱맨 프리팹에 들어갈 코드. 매개변수 int 값 패킹으로 변환함.
using UnityEngine;

public class VfxEventProxy : MonoBehaviour
{
    [SerializeField] private ParticleManager particleManager;

    private void Awake()
    {
        if (particleManager == null)
            particleManager = FindAnyObjectByType<ParticleManager>();//파티클 매니저 찾고
    }

    // 1개의 int에 vfxId/socket/policy를 패킹해서 전달
    // packed = vfxId | (socket << 8) | (policy << 16)
    private void VFX_StartOnSocket_Packed(int packed)
    {
        if (particleManager == null) return;

        Unpack(packed, out ParticleManager.VfxId vfxId, out ParticleManager.VfxSocket socket, out ParticleManager.VfxStopPolicy policy);

        // Start는 policy 무시(켜기)
        particleManager.PlayOnSocket(gameObject.name, vfxId, socket, Vector3.zero, Quaternion.identity);
    }

    private void VFX_StopOnSocket_Packed(int packed)//패킹된 vfx 멈추기
    {
        if (particleManager == null) return;

        Unpack(packed, out ParticleManager.VfxId vfxId, out ParticleManager.VfxSocket socket, out ParticleManager.VfxStopPolicy policy);
        particleManager.StopOnSocket(gameObject.name, vfxId, socket, policy);
    }

    // 투사체 발사: vfxId/socket만 필요하니 policy는 0으로 둬도 됨
    private void VFX_SpawnProjectile_Packed(int packed)
    {
        if (particleManager == null) return;

        Unpack(packed, out ParticleManager.VfxId vfxId, out ParticleManager.VfxSocket socket, out ParticleManager.VfxStopPolicy policy);
        particleManager.SpawnProjectileFromSocket(gameObject.name, vfxId, transform, socket);
    }

    private void Unpack(int packed, out ParticleManager.VfxId vfxId, out ParticleManager.VfxSocket socket, out ParticleManager.VfxStopPolicy policy)//int값 unpack 해서 받아오기
    {
        int id = (packed) & 0xFF;
        int so = (packed >> 8) & 0xFF;
        int po = (packed >> 16) & 0xFF;

        vfxId = (ParticleManager.VfxId)id;
        socket = (ParticleManager.VfxSocket)so;
        policy = (ParticleManager.VfxStopPolicy)po;
    }

    // 에디터에서 숫자 계산이 귀찮으면 아래 헬퍼를 Debug로 찍어서 쓰면 됨
    private static int Pack(ParticleManager.VfxId vfxId, ParticleManager.VfxSocket socket, ParticleManager.VfxStopPolicy policy)
    {
        return ((int)vfxId & 0xFF) | (((int)socket & 0xFF) << 8) | (((int)policy & 0xFF) << 16);
    }
    // Idle / Knockdown 복귀용
    private void VFX_ClearAll()
    {
        if (particleManager == null)
            particleManager = FindAnyObjectByType<ParticleManager>();

        if (particleManager == null) return;

        particleManager.ClearAllVFX(gameObject.name);
    }

}
