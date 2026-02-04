using System.Collections;
using UnityEngine;

public class ProjectileObject : MonoBehaviour
{
    [SerializeField] private float Velocity;
    public string whomake;
    public float whendestroy;
    public bool right;
    private void Start()
    {

    }
    void Update()
    {
        if (GetComponent<Collider2D>().isActiveAndEnabled)
            if (right == true)
            {
                transform.Translate(Vector2.right * Velocity * Time.deltaTime);
            }
            else
            {
                transform.Translate(Vector2.left * Velocity * Time.deltaTime);
            }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        bool destory = false;
        //Debug.Log($"충돌한 객체 이름 : {collision.transform.parent.name}, 발사체 만든 객체 이름 : {whomake}"); ;
        if(collision.transform.parent!=null)
        {
            if (whomake != collision.transform.parent.name)
            {
                destory = true;
            }
        }

        if (destory || collision.name=="Wall")   
        {
            GetComponent<Collider2D>().enabled = false;
            StartCoroutine(Disappear());
        }
            
    }

    IEnumerator Disappear()
    {

        yield return 0.5;//나중에 동적으로 변경
        //파티클 지울 타이밍
        Destroy(gameObject);
    }
}
