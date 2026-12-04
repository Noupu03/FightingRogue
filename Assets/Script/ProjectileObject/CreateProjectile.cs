using UnityEngine;

public class CreateProjectile : MonoBehaviour
{
    [SerializeField] private GameObject[] Projectilearray;

    // 애니메이션 이벤트에서 호출한다.
    public void CreatePro(int index)
    {
        if (index < 0 || index >= Projectilearray.Length) return;

        float facing = transform.localScale.x < 0f ? -1f : 1f;
        GameObject shot = Instantiate(Projectilearray[index], transform.position, Quaternion.identity);
        shot.transform.localScale = new Vector3(facing, 1f, 1f);
        shot.transform.GetChild(0).localScale = new Vector3(facing, 1f, 1f);

        shot.GetComponent<hitBox>().whoattack = name;

        ProjectileObject projectile = shot.GetComponent<ProjectileObject>();
        projectile.whomake = name;
        projectile.right = facing > 0f;
    }
}
