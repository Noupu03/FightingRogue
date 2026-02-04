using System.Collections;
using UnityEngine;

public class ProjectileObject : MonoBehaviour
{
    [SerializeField] private float Velocity;
    public string whomake;
    public int whendestroy;

    private void Start()
    {

    }
    void Update()
    {
        if (GetComponent<Collider2D>().isActiveAndEnabled)
            transform.Translate(Vector2.right * Velocity * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (whomake != collision.transform.name)
        {
            GetComponent<Collider2D>().enabled = false;
            StartCoroutine(Disappear());
        }

    }

    IEnumerator Disappear()
    {

        yield return 0.3f;
        //파티클 지울 타이밍
        Destroy(gameObject);
    }
}
