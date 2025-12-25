using UnityEngine;

[CreateAssetMenu]
public class Skill : ScriptableObject
{
    [SerializeField]
    private string skillName;
    [SerializeField]
    private string state;
    [SerializeField]
    private string input;

    private (string, string) Key;

    [SerializeField]
    private float value;
    //윗 커맨드 상태일때 타이밍 조건
    [SerializeField]
    private Object anim;
    //애니메이션과 연결함
    public void Action()
    {
    //실행
    }
}
