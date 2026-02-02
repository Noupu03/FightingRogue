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

    // ===== Command Customize용 (런타임에서만 사용) =====
    // 이 스킬이 어떤 "원본 스킬 에셋"에서 파생(클론)되었는지 추적용.
    // 원본 에셋이면 null, 클론이면 원본을 가리킴.
    [SerializeField]
    public Skill baseSkill;

    //애니메이션과 연결함
    private void Action()
    {
        //실행
    }

    private string SkillName => skillName;
    public string[] LastAnime => lastAnime;
    //public string[] Input => lastAnime;
    //public AnimationClip Anim => anim;
    //public SkillKey GetKey()
    //{
    //    return new SkillKey(lastAnime, lastAnime);
}
