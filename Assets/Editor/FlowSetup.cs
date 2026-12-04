using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 타이틀 씬, 메뉴용 에셋, 빌드 씬 목록을 만든다.
public static class FlowSetup
{
    private const string AssetsPath = "Assets/Resources/" + FlowAssets.ResourceName + ".asset";
    private const string TitlePath = "Assets/Scenes/" + GameFlow.TitleScene + ".unity";
    private const string MatchPath = "Assets/Scenes/" + GameFlow.MatchScene + ".unity";

    [MenuItem("FightingRogue/타이틀 씬과 빌드 목록 다시 만들기")]
    public static void Run()
    {
        CreateAssets();
        CreateTitleScene();

        // 빌드의 첫 씬은 타이틀이어야 한다.
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TitlePath, true),
            new EditorBuildSettingsScene(MatchPath, true),
        };
        AssetDatabase.SaveAssets();
    }

    private static void CreateAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        var assets = AssetDatabase.LoadAssetAtPath<FlowAssets>(AssetsPath);
        if (assets == null)
        {
            assets = ScriptableObject.CreateInstance<FlowAssets>();
            AssetDatabase.CreateAsset(assets, AssetsPath);
        }

        assets.mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Settings/Sound/MainAudioMixer.mixer");
        assets.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/DOSIyagiBoldface SDF.asset");
        assets.input = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/MakedAsset/InputData/InputData.inputactions");
        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
    }

    private static void CreateTitleScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FlowUI.Background;
        cameraObject.AddComponent<AudioListener>();

        new GameObject("TitleScreen").AddComponent<TitleScreen>();

        EditorSceneManager.SaveScene(scene, TitlePath);
    }
}
