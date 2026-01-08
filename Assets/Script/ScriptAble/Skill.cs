using UnityEngine;

[CreateAssetMenu]
public class Skill : ScriptableObject
{
    [SerializeField]
    public string skillName;
    [SerializeField]
    private string[] lastAnime;
    [SerializeField]
    public System.Collections.Generic.List<InputKey> command;
    //윗 커맨드 상태일때 타이밍 조건
    [SerializeField]
    public AnimationClip anim;
    [SerializeField]
    public int skillCost;//스킬 요구 코스트



    //애니메이션과 연결함
    public void Action()
    {
        //실행
    }

    public string SkillName => skillName;
    public string[] LastAnime => lastAnime;
    //public string[] Input => lastAnime;
    //public AnimationClip Anim => anim;
    //public SkillKey GetKey()
    //{
    //    return new SkillKey(lastAnime, lastAnime);
}
