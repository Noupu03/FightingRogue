using UnityEngine;

public class CreateProjectile : MonoBehaviour
{
    [SerializeField] GameObject[] Projectilearray;

    public void CreatePro(int index)
    {
        Instantiate(Projectilearray[index], transform.position, Quaternion.identity);
    }
}