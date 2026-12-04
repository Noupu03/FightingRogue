using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class RendererColorSetManager : MonoBehaviour
{
    // A/B: RGB 각 채널 최소 50(0~255 기준) 이상
    private const float MIN_AB_RGB_01 = 50f / 255f;

    // C End Color: 알파 최대 100(0~255 기준) 이하
    private const float MAX_C_END_A_01 = 100f / 255f;

    [System.Serializable]
    public class SetA
    {
        [Tooltip("A 세트 색. 알파는 고정(수정 불가), RGB는 각 채널 최소 50 이상으로 강제됩니다.")]
        public Color color = Color.white;

        [Header("Targets")]
        public List<SpriteRenderer> sprites = new();
        public List<LineRenderer> lines = new();
    }

    [System.Serializable]
    public class SetB
    {
        [Tooltip("B 세트 색. 알파는 고정(수정 불가), RGB는 각 채널 최소 50 이상으로 강제됩니다.")]
        public Color color = Color.white;

        [Header("Targets")]
        public List<LineRenderer> lines = new();
    }

    [System.Serializable]
    public class SetC
    {
        [Tooltip("C 세트 Trail Start Color (알파 포함 자유)")]
        public Color startColor = Color.white;

        [Tooltip("C 세트 Trail End Color (알파는 100 이하로 상한 고정)")]
        public Color endColor = Color.white;

        [Header("Targets")]
        public List<TrailRenderer> trails = new();
    }

    [Header("Color Sets")]
    public SetA A = new();
    public SetB B = new();
    public SetC C = new();

    private void OnEnable()
    {
        ApplyAll();
    }

    private void OnValidate()
    {
        // A/B: 알파 고정 + RGB 최소값 강제
        A.color = NormalizeABColor(A.color);
        B.color = NormalizeABColor(B.color);

        // C End: 알파 상한 100 이하 강제
        C.endColor = ClampCEndAlpha(C.endColor);

        ApplyAll();
    }

    [ContextMenu("Apply All")]
    public void ApplyAll()
    {
        ApplyA();
        ApplyB();
        ApplyC();
    }

    public void ApplyA()
    {
        Color rgb = NormalizeABColor(A.color);

        // SpriteRenderer.color: 기존 알파 유지, RGB만 세트 값으로 적용
        for (int i = 0; i < A.sprites.Count; i++)
        {
            var sr = A.sprites[i];
            if (!sr) continue;

            float prevA = sr.color.a;
            sr.color = new Color(rgb.r, rgb.g, rgb.b, prevA);
        }

        // LineRenderer.startColor: 기존 알파 유지, RGB만 세트 값으로 적용
        for (int i = 0; i < A.lines.Count; i++)
        {
            var lr = A.lines[i];
            if (!lr) continue;

            float prevA = lr.startColor.a;
            lr.startColor = new Color(rgb.r, rgb.g, rgb.b, prevA);
        }
    }

    public void ApplyB()
    {
        Color rgb = NormalizeABColor(B.color);

        // LineRenderer.endColor: 기존 알파 유지, RGB만 세트 값으로 적용
        for (int i = 0; i < B.lines.Count; i++)
        {
            var lr = B.lines[i];
            if (!lr) continue;

            float prevA = lr.endColor.a;
            lr.endColor = new Color(rgb.r, rgb.g, rgb.b, prevA);
        }
    }

    public void ApplyC()
    {
        // C End 알파 상한을 적용 직전에도 보장
        Color start = C.startColor;
        Color end = ClampCEndAlpha(C.endColor);

        for (int i = 0; i < C.trails.Count; i++)
        {
            var tr = C.trails[i];
            if (!tr) continue;

            tr.startColor = start;
            tr.endColor = end;
        }
    }

    // --- Helpers ---

    private static Color NormalizeABColor(Color c)
    {
        // 알파 수정 불가: 1로 고정(인스펙터에서 바꿔도 되돌아감)
        c.a = 1f;

        // RGB 각 채널 최소값 보정(어두워지는 것 방지)
        c.r = Mathf.Max(c.r, MIN_AB_RGB_01);
        c.g = Mathf.Max(c.g, MIN_AB_RGB_01);
        c.b = Mathf.Max(c.b, MIN_AB_RGB_01);

        return c;
    }

    private static Color ClampCEndAlpha(Color c)
    {
        c.a = Mathf.Min(c.a, MAX_C_END_A_01);
        return c;
    }
}
