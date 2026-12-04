using System.Collections;
using TMPro;
using UnityEngine;

// 한 플레이어가 이어 가고 있는 콤보 수 표시. MatchHud 가 플레이어마다 하나씩 만든다.
[RequireComponent(typeof(TMP_Text))]
public class ComboTextManager : MonoBehaviour
{
    private const float HoldSeconds = 0.8f;
    private const float FadeSeconds = 0.5f;

    private static readonly Color FinisherColor = new Color(1f, 0.15f, 0.15f);

    private TMP_Text label;
    private Color color = Color.white;
    private Coroutine fading;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        label.text = "";
    }

    public void SetColor(Color playerColor)
    {
        color = playerColor;
    }

    // 두 번째 타격부터 보여 준다. finisher 는 넉다운으로 끝나는 타격.
    public void Show(int hits, bool finisher)
    {
        if (hits < 2) return;

        StopFading();
        label.text = $"{hits} HIT";
        label.color = finisher ? FinisherColor : color;
        if (finisher) fading = StartCoroutine(Fade());
    }

    public void End()
    {
        if (label.text.Length == 0) return;

        StopFading();
        fading = StartCoroutine(Fade());
    }

    public void Clear()
    {
        StopFading();
        label.text = "";
    }

    private void StopFading()
    {
        if (fading != null) StopCoroutine(fading);
        fading = null;
    }

    private IEnumerator Fade()
    {
        yield return new WaitForSeconds(HoldSeconds);

        Color shown = label.color;
        for (float time = 0f; time < FadeSeconds; time += Time.deltaTime)
        {
            label.color = new Color(shown.r, shown.g, shown.b, 1f - time / FadeSeconds);
            yield return null;
        }

        label.text = "";
        fading = null;
    }
}
