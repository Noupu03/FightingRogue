using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

// 타이틀/메뉴 화면이 공통으로 쓰는 에셋 묶음. Resources/FlowAssets 에서 불러온다.
public class FlowAssets : ScriptableObject
{
    public const string ResourceName = "FlowAssets";

    public AudioMixer mixer;
    public TMP_FontAsset font;
    public InputActionAsset input; // 기본 키 설정

    private static FlowAssets instance;

    public static FlowAssets Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<FlowAssets>(ResourceName);
            return instance;
        }
    }
}
