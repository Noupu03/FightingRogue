using System.Collections.Generic;
using UnityEngine;

// 설정 값 저장(PlayerPrefs)과 적용
public static class GameSettings
{
    public const int VolumeSteps = 10;

    private const string MasterKey = "option.master";
    private const string BgmKey = "option.bgm";
    private const string SfxKey = "option.sfx";
    private const string WindowedKey = "option.windowed";
    private const string WidthKey = "option.width";
    private const string HeightKey = "option.height";

    // MainAudioMixer 에서 노출한 파라미터 이름
    private const string MasterParam = "Master";
    private const string BgmParam = "BGM";
    private const string SfxParam = "SFX";

    public static int Master
    {
        get => PlayerPrefs.GetInt(MasterKey, 8);
        set => SaveVolume(MasterKey, value);
    }

    public static int Bgm
    {
        get => PlayerPrefs.GetInt(BgmKey, 7);
        set => SaveVolume(BgmKey, value);
    }

    public static int Sfx
    {
        get => PlayerPrefs.GetInt(SfxKey, 10);
        set => SaveVolume(SfxKey, value);
    }

    // 믹서 값은 씬의 Start 이후에 넣어야 적용된다.
    public static void ApplyAudio()
    {
        FlowAssets assets = FlowAssets.Instance;
        if (assets == null || assets.mixer == null) return;

        assets.mixer.SetFloat(MasterParam, ToDecibel(Master));
        assets.mixer.SetFloat(BgmParam, ToDecibel(Bgm));
        assets.mixer.SetFloat(SfxParam, ToDecibel(Sfx));
    }

    private static void SaveVolume(string key, int value)
    {
        PlayerPrefs.SetInt(key, Mathf.Clamp(value, 0, VolumeSteps));
        PlayerPrefs.Save();
        ApplyAudio();
    }

    private static float ToDecibel(int step)
    {
        if (step <= 0) return -80f;
        return Mathf.Log10(step / (float)VolumeSteps) * 20f;
    }

    public static bool Windowed =>
        PlayerPrefs.GetInt(WindowedKey, Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 0) == 1;

    public static Vector2Int Resolution =>
        new Vector2Int(PlayerPrefs.GetInt(WidthKey, Screen.width), PlayerPrefs.GetInt(HeightKey, Screen.height));

    // 화면 UI 가 16:9 기준이라 16:9 해상도만 고를 수 있게 한다.
    public static List<Vector2Int> ResolutionChoices()
    {
        Vector2Int[] all =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160),
        };

        var result = new List<Vector2Int>();
        foreach (Vector2Int size in all)
        {
            if (size.x <= Display.main.systemWidth && size.y <= Display.main.systemHeight)
                result.Add(size);
        }

        if (result.Count == 0) result.Add(all[0]);
        return result;
    }

    public static void SetDisplay(bool windowed, Vector2Int size)
    {
        PlayerPrefs.SetInt(WindowedKey, windowed ? 1 : 0);
        PlayerPrefs.SetInt(WidthKey, size.x);
        PlayerPrefs.SetInt(HeightKey, size.y);
        PlayerPrefs.Save();

        Screen.SetResolution(size.x, size.y, windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
    }
}
