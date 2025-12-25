using UnityEngine;

[CreateAssetMenu]
public class Skill : ScriptableObject
{
    [SerializeField]
    public string skillName;
    [SerializeField]
    private string lastAnime;
    [SerializeField]
    private string input;

    private (string, string) Key;

    [SerializeField]
    private float value;
    //윗 커맨드 상태일때 타이밍 조건
    [SerializeField]
    private AnimationClip anim;
    //애니메이션과 연결함
    public void Action()
    {
        //실행
    }

    public string SkillName => skillName;
    public string LastAnime => lastAnime;
    public string Input => input;
    public float Value => value;
    public AnimationClip Anim => anim;

    public SkillKey GetKey()
    {
        return new SkillKey(lastAnime, input);
    }
}
