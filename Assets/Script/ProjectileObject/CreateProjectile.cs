using UnityEngine;

public class CreateProjectile : MonoBehaviour
{
    [SerializeField] GameObject[] Projectilearray;

    public void CreatePro(int index)
    {
        GameObject data = Instantiate(Projectilearray[index], transform.position, Quaternion.identity);
        data.transform.GetComponent<hitBox>().whoattack = transform.name;//나중에 이름 수정
        data.GetComponent<ProjectileObject>().whomake = transform.name;
        data.GetComponent<ProjectileObject>().right = this.transform.localScale.x == 1 ? true : false;
        data.transform.localScale = new Vector3(this.transform.localScale.x, 1, 1);
        data.transform.GetChild(0).localScale = new Vector3(this.transform.localScale.x, 1, 1);
    }
}
