using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Windows 빌드. 명령줄 인자:
//   -buildOutput <경로>   결과 exe 경로 (기본 Builds/Windows/FightingRogue.exe)
//   -excludeMusic         배경음악을 뺀 빌드 (배포용)
public static class FlowBuild
{
    public const string ExcludeMusicFlag = "-excludeMusic";
    private const string DefaultOutput = "Builds/Windows/FightingRogue.exe";

    [MenuItem("FightingRogue/Windows 빌드")]
    public static void BuildWindows()
    {
        string output = Argument("-buildOutput") ?? DefaultOutput;

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            // 음악 제외 여부가 이전 빌드의 캐시에 가려지지 않게 한다.
            options = BuildOptions.CleanBuildCache,
        });

        BuildSummary summary = report.summary;
        Debug.Log($"[FlowBuild] result={summary.result} errors={summary.totalErrors} output={output}");

        foreach (string audio in report.packedAssets
                     .SelectMany(packed => packed.contents)
                     .Select(info => info.sourceAssetPath)
                     .Where(path => path.EndsWith(".mp3") || path.EndsWith(".wav"))
                     .Distinct())
        {
            Debug.Log($"[FlowBuild] audio in build: {audio}");
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    public static bool HasArgument(string name)
    {
        return Environment.GetCommandLineArgs().Contains(name);
    }

    private static string Argument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}

// 빌드에 들어가는 씬 사본에서만 배경음악 목록을 비운다. 저장된 씬은 바뀌지 않는다.
public class FlowMusicExclusion : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || !FlowBuild.HasArgument(FlowBuild.ExcludeMusicFlag)) return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (AudioGroupAlphaEqualizer equalizer in root.GetComponentsInChildren<AudioGroupAlphaEqualizer>(true))
            {
                var serialized = new SerializedObject(equalizer);
                serialized.FindProperty("clipsToSpawn").ClearArray();
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
