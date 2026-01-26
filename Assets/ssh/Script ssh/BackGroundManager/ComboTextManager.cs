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
    [SerializeField] private Color32 normalColor = new Color32(255, 255, 255, 255); // 기본 색
    [SerializeField] private Color32 knockDownColor = new Color32(255, 0, 0, 255);  // 넉다운 색

    [Header("Alpha Rules")]
    [SerializeField, Range(0, 255)] private int minAlpha = 1;        // 콤보 끊김/00일 때 알파(요구: 1)
    [SerializeField, Range(0, 50)] private int alphaPerComboStep = 5; // 콤보 1 증가당 알파 증가량(인스펙터 조절)

    [Header("Fade Curve (Ease-Out)")]
    [SerializeField, Range(0.5f, 5f)] private float fadeEasePower = 2.2f; // 클수록 초반 급하강, 후반 완만(우하향 곡선)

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

        // 현재 알파(유지용)
        Color32 current = (Color32)comboText.color;
        byte currentA = current.a;

        Color32 c;
        byte targetA;

        if (endByKnockDown)
        {
            // ===== 넉다운: 알파값 변경 X, RGB만 레드로 =====
            c = knockDownColor;
            targetA = currentA; // 알파 유지
        }
        else
        {
            // 기본 색 + 알파(콤보 타수 비례, 1타당 +alphaPerComboStep)
            c = normalColor;

            int a = minAlpha + (combo * alphaPerComboStep);
            a = Mathf.Clamp(a, 0, 255);
            targetA = (byte)a;
        }

        c.a = targetA;
        comboText.color = c;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToMin());
    }

    // 콤보 끊김 처리 (넉다운 여부 무관): 00 + 알파 1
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

    private IEnumerator Co_HoldThenFadeToMin()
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

            // ===== 우하향 곡선(Ease-Out) =====
            // u=0 -> 0, u=1 -> 1
            // ease = 1 - (1-u)^p  (p>1일수록 초반 가파르게 내려가고 후반 완만)
            float ease = 1f - Mathf.Pow(1f - u, fadeEasePower);

            byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(startA, endA, ease));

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
