using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어별 키 설정. PlayerPrefs 에 저장하고 입력 에셋에 덮어쓴다.
public static class KeyBindings
{
    // 입력 에셋의 액션 맵 이름이자 플레이어 오브젝트 이름
    public static readonly string[] Maps = { "P1", "P2" };

    public static readonly (string action, string label)[] Actions =
    {
        ("Up", "위"),
        ("Down", "아래 / 앉기"),
        ("Left", "왼쪽"),
        ("Right", "오른쪽"),
        ("Jump", "점프"),
        ("weekAttack", "약공격"),
        ("StrongAttack", "강공격"),
        ("Shield", "방어"),
        ("Ultimate", "궁극기"),
        ("Burst", "버스트"),
    };

    public static event Action Changed;

    private static InputActionAsset Source => FlowAssets.Instance.input;

    public static string GetPath(string map, string action)
    {
        return PlayerPrefs.GetString(PrefKey(map, action), DefaultPath(map, action));
    }

    // 이미 다른 곳에 쓰는 키라면 두 곳의 키를 맞바꾼다.
    public static void Assign(string map, string action, string path)
    {
        string previous = GetPath(map, action);
        foreach (string otherMap in Maps)
        {
            foreach ((string otherAction, _) in Actions)
            {
                if (otherMap == map && otherAction == action) continue;
                if (GetPath(otherMap, otherAction) == path)
                    PlayerPrefs.SetString(PrefKey(otherMap, otherAction), previous);
            }
        }

        PlayerPrefs.SetString(PrefKey(map, action), path);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void ResetToDefault()
    {
        foreach (string map in Maps)
        {
            foreach ((string action, _) in Actions) PlayerPrefs.DeleteKey(PrefKey(map, action));
        }
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void Apply(InputActionAsset asset)
    {
        foreach (string map in Maps)
        {
            foreach ((string action, _) in Actions)
            {
                asset.FindActionMap(map, true).FindAction(action, true).ApplyBindingOverride(0, GetPath(map, action));
            }
        }
    }

    // 화면에 보여 줄 키 이름
    public static string Label(string map, string action)
    {
        string path = GetPath(map, action);
        string key = path.Substring(path.LastIndexOf('/') + 1);

        switch (key)
        {
            case "upArrow": return "↑";
            case "downArrow": return "↓";
            case "leftArrow": return "←";
            case "rightArrow": return "→";
        }
        if (key.Length == 7 && key.StartsWith("numpad")) return "숫자패드 " + key[6];

        string name = InputControlPath.ToHumanReadableString(path,
            InputControlPath.HumanReadableStringOptions.OmitDevice);
        return name.Length == 1 ? name.ToUpperInvariant() : name;
    }

    private static string DefaultPath(string map, string action)
    {
        return Source.FindActionMap(map, true).FindAction(action, true).bindings[0].path;
    }

    private static string PrefKey(string map, string action)
    {
        return $"key.{map}.{action}";
    }
}
