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
    private int comboUiVersion = 0;

    private void Awake()
    {
        comboText = GetComponent<TMP_Text>();
        BreakCombo();
    }

    // 콤보 증가/갱신
    public void SetCombo(int combo, bool endByKnockDown)
    {
        if (comboText == null) return;

        pendingResetToZero = false;   // 새 콤보 들어오면 브레이크 예약 취소
        comboUiVersion += 1;
        int myVersion = comboUiVersion;

        combo = Mathf.Clamp(combo, 0, 10);
        comboText.text = combo.ToString("00");

        int a = minAlpha + (combo * alphaPerComboStep);
        a = Mathf.Clamp(a, 0, 255);
        byte comboAlpha = (byte)a;

        Color32 c = endByKnockDown ? knockDownColor : normalColor;
        c.a = comboAlpha;
        comboText.color = c;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToMin(myVersion));
    }


    // 콤보 끊김 신호: 즉시 00으로 바꾸지 말고 "홀드+페이드"를 정상 수행 후 00으로
    public void BreakCombo()
    {
        if (comboText == null) return;

        pendingResetToZero = true;

        // 브레이크도 하나의 이벤트로 취급해서 토큰 갱신
        comboUiVersion += 1;
        int myVersion = comboUiVersion;

        // 이미 코루틴이 돌아가고 있어도, 타이밍 꼬임 방지 위해 '지금부터' 다시 스케줄
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Co_HoldThenFadeToMin(myVersion));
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


    private IEnumerator Co_HoldThenFadeToMin(int myVersion)
    {
        if (holdSeconds > 0f)
            yield return new WaitForSeconds(holdSeconds);

        if (comboText == null) yield break;
        if (myVersion != comboUiVersion) yield break;

        Color32 start = (Color32)comboText.color;
        byte startA = start.a;
        byte endA = (byte)Mathf.Clamp(minAlpha, 0, 255);

        if (startA > endA)
        {
            float t = 0f;
            while (t < fadeSeconds)
            {
                if (myVersion != comboUiVersion) yield break;

                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / fadeSeconds);

                float curve = fadeCurve.Evaluate(u); // 1 -> 0
                byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(endA, startA, curve));

                Color32 c = (Color32)comboText.color;
                c.a = a;
                comboText.color = c;

                yield return null;
            }
        }

        if (myVersion != comboUiVersion) yield break;

        // 페이드 끝나면 "00"으로 정리(배경에 남지 않게)
        comboText.text = "00";
        Color32 final = normalColor;
        final.a = endA;
        comboText.color = final;

        routine = null;
    }
}
