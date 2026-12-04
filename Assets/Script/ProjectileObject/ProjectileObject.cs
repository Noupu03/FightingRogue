using System.Collections;
using UnityEngine;

// 날아가는 발사체. 상대나 벽에 닿거나 수명이 다하면 사라진다.
public class ProjectileObject : MonoBehaviour
{
    [SerializeField] private float Velocity;
    public string whomake;
    public float whendestroy; // 수명(초)
    public bool right;

    private Collider2D body;
    private float age;

    public float Direction => right ? 1f : -1f;

    private void Awake()
    {
        body = GetComponent<Collider2D>();
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (whendestroy > 0f && age >= whendestroy)
        {
            Destroy(gameObject);
            return;
        }

        // 판정이 켜진 뒤부터 날아간다.
        if (body.isActiveAndEnabled)
        {
            transform.Translate(Vector2.right * (Direction * Velocity * Time.deltaTime));
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Transform parent = other.transform.parent;
        PlayerManager players = PlayerManager.Current;
        bool hitOpponent = parent != null && players != null
            && players.IndexOf(parent.name) >= 0 && parent.name != whomake;
        bool hitWall = other.gameObject.layer == LayerMask.NameToLayer("Wall");
        if (!hitOpponent && !hitWall) return;

        body.enabled = false;
        StartCoroutine(Disappear());
    }

    // 같은 충돌을 hitBox 도 처리할 수 있게 한 프레임 뒤에 없앤다.
    private IEnumerator Disappear()
    {
        yield return null;
        Destroy(gameObject);
    }
}
