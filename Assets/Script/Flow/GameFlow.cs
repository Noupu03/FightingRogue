using UnityEngine;
using UnityEngine.SceneManagement;

// 화면 전환과 게임 종료. 타이틀 -> 대전 -> 결과 -> 타이틀
public static class GameFlow
{
    public const string TitleScene = "Title";
    public const string MatchScene = "ssh";

    public static void LoadTitle() => Load(TitleScene);

    // 대전 씬을 새로 불러오므로 점수, 코스트, 해금 스킬이 모두 처음 상태가 된다.
    public static void StartMatch() => Load(MatchScene);

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void Load(string scene)
    {
        // 일시정지나 히트스톱 도중에 넘어가도 시간이 멈춘 채 남지 않게 한다.
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
