using UnityEngine;

public class CreateProjectile : MonoBehaviour
{
    [SerializeField] GameObject[] Projectilearray;

    public void CreatePro(int index)
    {

        GameObject data = Instantiate(Projectilearray[index], transform.position, Quaternion.identity);
        data.transform.GetComponent<hitBox>().whoattack = transform.name;//나중에 이름 수정
        Debug.Log($"transform.position = {transform.name}");
        data.GetComponent<ProjectileObject>().whomake = transform.name;
    }
}
