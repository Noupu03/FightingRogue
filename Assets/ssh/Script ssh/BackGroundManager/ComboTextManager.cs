using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class ComboTextManager : MonoBehaviour
{
    private TMP_Text comboText;
    private Coroutine routine;

    [Header("Timing")]
    [SerializeField] private float holdSeconds = 1f;   // 알파 유지 시간
    [SerializeField] private float fadeSeconds = 0.5f; // 페이드아웃에 걸리는 시간

    [Header("Colors (Inspector Tuning)")]
    [SerializeField] private Color32 normalColor = new Color32(255, 255, 255, 255);
    [SerializeField] private Color32 knockDownColor = new Color32(255, 0, 0, 255);

    [Header("Alpha Rules")]
    [SerializeField, Range(0, 25)] private int minAlpha = 1;
    [SerializeField, Range(0, 50)] private int alphaPerComboStep = 5;

    [Header("Fade Curve")]
    [Tooltip("X=시간(0~1), Y=알파 비율(1→0). 기본은 우하향 곡선")]
    [SerializeField]
    private AnimationCurve fadeCurve =
        new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f)
        );

    private void Awake()
    {
        comboText = GetComponent<TMP_Text>();
        BreakCombo();
    }

    // 콤보 증가/갱신
    public void SetCombo(int combo, bool endByKnockDown)
    {
        if (comboText == null) return;

        combo = Mathf.Clamp(combo, 0, 10);
        comboText.text = combo.ToString("00");

        int a = minAlpha + (combo * alphaPerComboStep);
        a = Mathf.Clamp(a, 0, 255);
        byte comboAlpha = (byte)a;

        Color32 c = endByKnockDown ? knockDownColor : normalColor;
        c.a = comboAlpha;
        comboText.color = c;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToMin());
    }

    // 콤보 끊김 신호: 즉시 00으로 바꾸지 말고 "홀드+페이드"를 정상 수행 후 00으로
    public void BreakCombo()
    {
        if (comboText == null) return;

        // 코루틴이 돌고 있으면 "종료 목표"만 예약
        // => Co_HoldThenFadeToMin 끝에서 00으로 내려주도록 함
        pendingResetToZero = true;

        // 이미 코루틴이 돌고 있지 않다면 바로 스케줄 시작
        if (routine == null)
            routine = StartCoroutine(Co_HoldThenFadeToMin());
    }

    // 강제 리셋: 즉시 00 + minAlpha (라운드 종료/강제 초기화용)
    public void ResetComboImmediate()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        pendingResetToZero = false;

        if (comboText == null) return;

        comboText.text = "00";
        Color32 c = normalColor;
        c.a = (byte)minAlpha;
        comboText.color = c;
    }

    // ===== 내부 플래그 추가 =====
    private bool pendingResetToZero = false;


    private IEnumerator Co_HoldThenFadeToMin()
    {
        if (holdSeconds > 0f)
            yield return new WaitForSeconds(holdSeconds);

        Color32 start = (Color32)comboText.color;
        byte startA = start.a;
        byte endA = (byte)minAlpha;

        if (startA <= endA) yield break;

        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / fadeSeconds);

            // AnimationCurve 기반 우하향 페이드
            float curve = fadeCurve.Evaluate(u); // 1 → 0
            byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(endA, startA, curve));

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
