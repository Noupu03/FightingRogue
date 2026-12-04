using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 대전 중 일시정지 메뉴와 승패가 갈린 뒤의 결과 화면. GameManager 가 만든다.
public class MatchMenu : MonoBehaviour
{
    private const float ResultDelaySeconds = 2f;

    private PlayerManager players;
    private Transform canvas;
    private GameObject shade;
    private TextMeshProUGUI banner;
    private MenuScreens screens;
    private MenuPage moves;
    private bool matchOver;
    private GameObject selectionBeforePause;

    public static bool IsPaused { get; private set; }

    public static MatchMenu Create(PlayerManager players)
    {
        var menu = new GameObject("MatchMenu").AddComponent<MatchMenu>();
        menu.players = players;
        menu.Build();
        return menu;
    }

    private void Build()
    {
        IsPaused = false;
        FlowUI.EnsureEventSystem();

        // 해상도를 바꿔도 대전 화면 UI 가 같은 배치로 보이게 한다.
        foreach (CanvasScaler scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
                FlowUI.ScaleWithScreen(scaler);
        }

        canvas = FlowUI.CreateCanvas("MatchMenuCanvas", 500).transform;
        canvas.SetParent(transform, false);

        Image dim = FlowUI.CreateImage("Shade", canvas, FlowUI.Dim);
        FlowUI.Stretch(dim.rectTransform);
        shade = dim.gameObject;
        shade.SetActive(false);

        banner = FlowUI.CreateText(canvas, "", 200f, Color.white, Vector2.zero);
        FlowUI.Stretch(banner.rectTransform);
        banner.gameObject.SetActive(false);

        var pause = new MenuPage(canvas, "Pause");
        pause.Text("일시정지", 80f, Color.white, 140f);
        pause.Button("계속하기", Resume);
        pause.Button("기술표", () => screens.Open(moves));
        pause.Button("설정", () => screens.OpenSettings());
        pause.Button("조작법", () => screens.OpenControls());
        pause.Button("타이틀로", GameFlow.LoadTitle);
        pause.Button("게임 종료", GameFlow.Quit);

        screens = new MenuScreens(canvas, pause);
        moves = MoveListPage.Create(canvas, players, () => screens.OpenHome());
    }

    private void Start()
    {
        GameSettings.ApplyAudio();
    }

    private void OnDestroy()
    {
        IsPaused = false;
    }

    private void Update()
    {
        if (KeyCapture.Active) return;

        Keyboard keyboard = Keyboard.current;
        if (!matchOver && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (!IsPaused) Pause();
            else if (!screens.Back()) Resume();
        }

        screens.Current?.KeepSelection();
    }

    private void LateUpdate()
    {
        // 히트스톱이 끝나며 시간을 다시 흐르게 해도 일시정지는 유지한다.
        if (IsPaused) Time.timeScale = 0f;
    }

    public void ShowResult(int winnerIndex, int p1Wins, int p2Wins)
    {
        if (matchOver) return;
        matchOver = true;
        StartCoroutine(ResultRoutine(winnerIndex, p1Wins, p2Wins));
    }

    private IEnumerator ResultRoutine(int winnerIndex, int p1Wins, int p2Wins)
    {
        bool knockOut = players.GetHp(1 - winnerIndex) <= 0f;
        banner.text = knockOut ? "K.O." : "TIME OVER";
        banner.gameObject.SetActive(true);

        // 마지막 타격 연출을 보여 준 뒤 결과를 띄운다.
        yield return new WaitForSecondsRealtime(ResultDelaySeconds);

        players.SetMenuLock(true);
        banner.gameObject.SetActive(false);
        shade.SetActive(true);

        var result = new MenuPage(canvas, "Result");
        result.Text($"PLAYER {winnerIndex + 1} 승리", 120f, winnerIndex == 0 ? FlowUI.P1 : FlowUI.P2, 180f);
        result.Text($"{p1Wins} : {p2Wins}", 80f, Color.white, 140f);
        result.Button("타이틀로", GameFlow.LoadTitle);
        result.Button("다시 하기", GameFlow.StartMatch);
        result.Button("게임 종료", GameFlow.Quit);
        screens.Open(result);
    }

    private void Pause()
    {
        IsPaused = true;
        selectionBeforePause = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        players.SetMenuLock(true);
        Time.timeScale = 0f;
        shade.SetActive(true);
        screens.OpenHome();
    }

    private void Resume()
    {
        IsPaused = false;
        screens.Close();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(selectionBeforePause);

        shade.SetActive(false);
        Time.timeScale = 1f;
        players.SetMenuLock(false);
    }
}
