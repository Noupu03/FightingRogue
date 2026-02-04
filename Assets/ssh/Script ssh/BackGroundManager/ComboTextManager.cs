using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class ComboTextManager : MonoBehaviour
{
    private TMP_Text comboText;
    private Coroutine routine;

    [Header("Timing")]
    [SerializeField] private float holdSeconds = 1f;
    [SerializeField] private float fadeSeconds = 2f;   // 2초 페이드

    [Header("Font Size Scaling (Combo 0 -> 10)")]
    [SerializeField] private float minFontSize = 3f;    // 0 (정규화 0)
    [SerializeField] private float maxFontSize = 3.5f;  // 1 (정규화 1)

    [Header("Colors (Inspector Tuning)")]
    [SerializeField] private Color32 normalColor = new Color32(255, 255, 255, 255);
    [SerializeField] private Color32 knockDownColor = new Color32(255, 0, 0, 255);

    [Header("Alpha Rules")]
    [SerializeField, Range(0, 25)] private int minAlpha = 0;
    [SerializeField, Range(0, 50)] private int alphaPerComboStep = 5;

    [Header("Fade Curve")]
    [Tooltip("X=시간(0~1), Y=비율(1→0). 알파/폰트 모두 동일 곡선 사용")]
    [SerializeField]
    private AnimationCurve fadeCurve =
        new AnimationCurve(
            new Keyframe(0.00f, 1.00f, 0f, -12f),
            new Keyframe(0.05f, 0.35f, 0f, -10f),
            new Keyframe(0.15f, 0.15f, 0f, -6f),
            new Keyframe(1.00f, 0.00f, 0f, 0f)
        );

    private int comboUiVersion = 0;
    private bool pendingResetToZero = false;

    private void Awake()
    {
        comboText = GetComponent<TMP_Text>();
        ResetComboImmediate();
    }

    // 콤보 증가/갱신
    public void SetCombo(int combo, bool endByKnockDown)
    {
        if (comboText == null) return;

        pendingResetToZero = false;
        comboUiVersion += 1;
        int myVersion = comboUiVersion;

        combo = Mathf.Clamp(combo, 0, 10);

        // 콤보(0~10) -> 폰트( min~max )
        float combo01 = combo / 10f;
        comboText.fontSize = Mathf.Lerp(minFontSize, maxFontSize, combo01);

        comboText.text = combo.ToString("00");

        int a = minAlpha + (combo * alphaPerComboStep);
        a = Mathf.Clamp(a, 0, 255);
        byte comboAlpha = (byte)a;

        Color32 c = endByKnockDown ? knockDownColor : normalColor;
        c.a = comboAlpha;
        comboText.color = c;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToZero(myVersion));
    }

    // 콤보 끊김 신호
    public void BreakCombo()
    {
        if (comboText == null) return;

        pendingResetToZero = true;

        comboUiVersion += 1;
        int myVersion = comboUiVersion;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToZero(myVersion));
    }

    // 강제 리셋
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
        comboText.fontSize = minFontSize;

        Color32 c = normalColor;
        c.a = (byte)Mathf.Clamp(minAlpha, 0, 255);
        comboText.color = c;
    }

    private IEnumerator Co_HoldThenFadeToZero(int myVersion)
    {
        if (holdSeconds > 0f)
            yield return new WaitForSeconds(holdSeconds);

        if (comboText == null) yield break;
        if (myVersion != comboUiVersion) yield break;

        // 마지막 알파(절대값)
        byte startA = ((Color32)comboText.color).a;

        // 폰트 정규화(0=minFontSize, 1=maxFontSize)에서 시작값을 잡고,
        // 동일 곡선(1->0)로 0까지 떨어뜨림
        float startFont01;
        if (Mathf.Approximately(minFontSize, maxFontSize))
            startFont01 = 0f;
        else
            startFont01 = Mathf.Clamp01(Mathf.InverseLerp(minFontSize, maxFontSize, comboText.fontSize));

        if (fadeSeconds > 0f)
        {
            float t = 0f;
            while (t < fadeSeconds)
            {
                if (myVersion != comboUiVersion) yield break;

                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / fadeSeconds);

                // 1 -> 0
                float ratio = Mathf.Clamp01(fadeCurve.Evaluate(u));

                // Alpha: 마지막 알파 * ratio
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(startA * ratio), 0, 255);
                Color32 c = (Color32)comboText.color;
                c.a = a;
                comboText.color = c;

                // Font: (정규화 시작값) * ratio -> 다시 min~max로 변환
                float font01 = startFont01 * ratio;
                comboText.fontSize = Mathf.Lerp(minFontSize, maxFontSize, font01);

                yield return null;
            }
        }

        if (myVersion != comboUiVersion) yield break;

        comboText.text = "00";
        comboText.fontSize = minFontSize;

        Color32 final = normalColor;
        final.a = 0;
        comboText.color = final;

        routine = null;
    }
}
