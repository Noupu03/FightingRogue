using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 타이틀 화면
public class TitleScreen : MonoBehaviour
{
    private MenuScreens screens;

    private void Start()
    {
        Time.timeScale = 1f;
        GameSettings.ApplyAudio();
        FlowUI.EnsureEventSystem();

        Transform canvas = FlowUI.CreateCanvas("TitleCanvas", 100).transform;

        Image back = FlowUI.CreateImage("Background", canvas, FlowUI.Background);
        FlowUI.Stretch(back.rectTransform);
        Stripe(canvas, FlowUI.P1, 0f, 0.012f);
        Stripe(canvas, FlowUI.P2, 0.988f, 1f);

        var main = new MenuPage(canvas, "Main");
        main.Text("FIGHTING ROGUE", 128f, Color.white, 170f);
        main.Text("커맨드 조합 × 로그라이크  ·  2인 로컬 대전", 34f, FlowUI.Subtle, 110f);
        main.Button("게임 시작", GameFlow.StartMatch);
        main.Button("설정", () => screens.OpenSettings());
        main.Button("조작법", () => screens.OpenControls());
        main.Button("게임 종료", GameFlow.Quit);

        screens = new MenuScreens(canvas, main);
        screens.OpenHome();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (!KeyCapture.Active && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            screens.Back();

        if (!KeyCapture.Active) screens.Current?.KeepSelection();
    }

    private static void Stripe(Transform parent, Color color, float from, float to)
    {
        Image stripe = FlowUI.CreateImage("Stripe", parent, color);
        FlowUI.SetAnchors(stripe.rectTransform, new Vector2(from, 0f), new Vector2(to, 1f));
    }
}
