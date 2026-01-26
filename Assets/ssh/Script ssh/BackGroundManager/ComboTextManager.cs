using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class ComboTextManager : MonoBehaviour
{
    private TMP_Text comboText;
    private Coroutine routine;

    [Header("Timing")]
    [SerializeField] private float holdSeconds = 1f;   // 변경된 알파 1초 유지
    [SerializeField] private float fadeSeconds = 0.5f; // 0.5초 내로 1까지 감소

    [Header("Colors (Inspector Tuning)")]
    [SerializeField] private Color32 normalColor = new Color32(255, 255, 255, 255);   // 기본 색
    [SerializeField] private Color32 knockDownColor = new Color32(255, 0, 0, 255);    // 넉다운 색(요구: 빨강)

    [Header("Alpha Rules")]
    [SerializeField, Range(0, 255)] private int minAlpha = 1;          // 최소 알파(00일 때도 1)
    [SerializeField, Range(0, 255)] private int knockDownAlpha = 60;   // 넉다운 종료 시 알파 60

    private void Awake()
    {
        comboText = GetComponent<TMP_Text>();
        ResetCombo(); // 시작 시 00
    }

    // 콤보 증가/갱신
    public void SetCombo(int combo, bool endByKnockDown)
    {
        if (comboText == null) return;

        combo = Mathf.Clamp(combo, 0, 10);

        // 숫자 포맷: 01, 06, 10
        comboText.text = combo.ToString("00");

        Color32 c;
        byte targetA;

        if (endByKnockDown)
        {
            // 넉다운으로 콤보 종료
            c = knockDownColor;
            targetA = (byte)Mathf.Clamp(knockDownAlpha, 0, 255);
        }
        else
        {
            // 기본 색 + 알파(콤보 타수 비례) 1부터 +1 => A = combo (최소 1)
            c = normalColor;

            int a = combo;
            if (a < minAlpha) a = minAlpha;

            targetA = (byte)Mathf.Clamp(a, 0, 255);
        }

        c.a = targetA;
        comboText.color = c;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToOne());
    }

    // 콤보 끊김 처리 (넉다운 여부 무관): 00으로 줄어야 함
    public void ResetCombo()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (comboText == null) return;

        comboText.text = "00";

        Color32 c = normalColor;
        c.a = (byte)Mathf.Clamp(minAlpha, 0, 255);
        comboText.color = c;
    }

    private IEnumerator Co_HoldThenFadeToOne()
    {
        if (holdSeconds > 0f)
            yield return new WaitForSeconds(holdSeconds);

        Color32 start = (Color32)comboText.color;
        byte startA = start.a;
        byte endA = (byte)Mathf.Clamp(minAlpha, 0, 255);

        if (startA <= endA) yield break;

        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            float u = (fadeSeconds <= 0f) ? 1f : Mathf.Clamp01(t / fadeSeconds);

            byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(startA, endA, u));

            Color32 c = (Color32)comboText.color;
            c.a = a;
            comboText.color = c;

            yield return null;
        }

        Color32 final = (Color32)comboText.color;
        final.a = endA;
        comboText.color = final;
    }
}
