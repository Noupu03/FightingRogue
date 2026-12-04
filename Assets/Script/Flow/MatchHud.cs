using System;
using System.Collections;
using TMPro;
using UnityEngine;

// 대전 중 화면 연출: 라운드 시작·종료 글자와 플레이어별 콤보 수. GameManager 가 만든다.
public class MatchHud : MonoBehaviour
{
    private const float RoundSeconds = 1f;
    private const float FightSeconds = 0.5f;
    private const float KnockOutSeconds = 0.9f;
    private const float WinnerSeconds = 1.4f;

    private readonly ComboTextManager[] combos = new ComboTextManager[2];
    private TextMeshProUGUI title;
    private TextMeshProUGUI subtitle;
    private Coroutine routine;

    public static MatchHud Create(PlayerManager players)
    {
        var hud = new GameObject("MatchHud").AddComponent<MatchHud>();
        hud.Build();
        players.ComboChanged += hud.ShowCombo;
        players.ComboEnded += hud.EndCombo;
        return hud;
    }

    private void Build()
    {
        Transform canvas = FlowUI.CreateCanvas("MatchHudCanvas", 200).transform;
        canvas.SetParent(transform, false);

        title = Line(canvas, 160f, 0.52f, 0.72f);
        subtitle = Line(canvas, 64f, 0.43f, 0.52f);

        combos[0] = Combo(canvas, 0.03f, 0.25f, FlowUI.P1);
        combos[1] = Combo(canvas, 0.75f, 0.97f, FlowUI.P2);
    }

    private static TextMeshProUGUI Line(Transform parent, float size, float bottom, float top)
    {
        TextMeshProUGUI text = FlowUI.CreateText(parent, "", size, Color.white, Vector2.zero);
        FlowUI.SetAnchors(text.rectTransform, new Vector2(0f, bottom), new Vector2(1f, top));
        return text;
    }

    private static ComboTextManager Combo(Transform parent, float left, float right, Color color)
    {
        TextMeshProUGUI text = FlowUI.CreateText(parent, "", 72f, color, Vector2.zero);
        FlowUI.SetAnchors(text.rectTransform, new Vector2(left, 0.62f), new Vector2(right, 0.72f));
        var combo = text.gameObject.AddComponent<ComboTextManager>();
        combo.SetColor(color);
        return combo;
    }

    public void PlayRoundIntro(int round, Action onFight)
    {
        Restart(Intro(round, onFight));
    }

    // winner: 0 = P1, 1 = P2, -1 = 무승부
    public void PlayRoundEnd(string headline, int winner, Action done)
    {
        Restart(Ending(headline, winner, done));
    }

    // 상점이나 결과 화면으로 넘어갈 때 지운다.
    public void Clear()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        title.text = "";
        subtitle.text = "";
        combos[0].Clear();
        combos[1].Clear();
    }

    private void ShowCombo(int attacker, int hits, bool finisher)
    {
        combos[attacker].Show(hits, finisher);
    }

    private void EndCombo(int attacker)
    {
        combos[attacker].End();
    }

    private void Restart(IEnumerator next)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(next);
    }

    private IEnumerator Intro(int round, Action onFight)
    {
        combos[0].Clear();
        combos[1].Clear();
        title.color = Color.white;
        title.text = $"ROUND {round}";
        subtitle.text = "";
        yield return Hold(RoundSeconds);

        title.color = FlowUI.Accent;
        title.text = "FIGHT!";
        onFight();
        yield return Hold(FightSeconds);

        title.text = "";
        routine = null;
    }

    private IEnumerator Ending(string headline, int winner, Action done)
    {
        title.color = Color.white;
        title.text = headline;
        subtitle.text = "";
        yield return Hold(KnockOutSeconds);

        subtitle.color = winner < 0 ? Color.white : winner == 0 ? FlowUI.P1 : FlowUI.P2;
        subtitle.text = winner < 0 ? "무승부" : $"PLAYER {winner + 1} 라운드 승리";
        yield return Hold(WinnerSeconds);

        title.text = "";
        subtitle.text = "";
        routine = null;
        done();
    }

    // 히트스톱의 영향은 받지 않고, 일시정지 중에는 멈춘다.
    private static IEnumerator Hold(float seconds)
    {
        for (float time = 0f; time < seconds;)
        {
            yield return null;
            if (!MatchMenu.IsPaused) time += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        }
    }
}
