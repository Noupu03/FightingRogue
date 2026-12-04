using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 타이틀 화면
public class TitleScreen : MonoBehaviour
{
    private MenuPage main;
    private MenuPage settings;
    private MenuPage controls;
    private MenuPage current;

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

        main = new MenuPage(canvas, "Main");
        main.Text("FIGHTING ROGUE", 128f, Color.white, 170f);
        main.Text("커맨드 조합 × 로그라이크  ·  2인 로컬 대전", 34f, FlowUI.Subtle, 110f);
        main.Button("게임 시작", GameFlow.StartMatch);
        main.Button("설정", () => Open(settings));
        main.Button("조작법", () => Open(controls));
        main.Button("게임 종료", GameFlow.Quit);

        settings = CommonPages.Settings(canvas, () => Open(main));
        controls = CommonPages.Controls(canvas, () => Open(main));

        Open(main);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && current != main)
            Open(main);

        current?.KeepSelection();
    }

    private void Open(MenuPage page)
    {
        current?.Hide();
        current = page;
        current.Show();
    }

    private static void Stripe(Transform parent, Color color, float from, float to)
    {
        Image stripe = FlowUI.CreateImage("Stripe", parent, color);
        FlowUI.SetAnchors(stripe.rectTransform, new Vector2(from, 0f), new Vector2(to, 1f));
    }
}
