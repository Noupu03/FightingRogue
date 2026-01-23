using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class AfterimageTrail2D : MonoBehaviour
{
    private const int SPRITE_COUNT = 5;
    private const int LINE_COUNT = 5;

    // 내부 로직용
    private enum AfterimageColorMode
    {
        CustomTint = 0,        // tintGradient 그대로 사용
        RandomTint = 1,        // tintGradient * (랜덤 RGB) 사용 (알파는 tintGradient의 알파)
        SourceSpriteColor = 2  // 스프라이트는 원본 색 유지 + 알파만 tintGradient 알파로 페이드, 라인은 원본 그라디언트 유지 + 알파만 페이드
    }

    public enum SortingMode
    {
        FromSourceWithOffset,
        Override
    }

    [Header("Sources (Children Renderers)")]
    [SerializeField] private SpriteRenderer[] spriteSources = new SpriteRenderer[SPRITE_COUNT];
    [SerializeField] private LineRenderer[] lineSources = new LineRenderer[LINE_COUNT];

    [Header("Event / Sampling")]
    [SerializeField] private float sampleInterval = 0.03f;   // 0이면 매 프레임 캡처
    [SerializeField] private float activeDuration = 0f;      // 0이면 Stop 호출까지 유지

    [Header("Afterimage Lifetime")]
    [SerializeField] private float lifetime = 0.25f;

    [Header("Color Mode (Animatable Int)")]
    [SerializeField, Tooltip("Animation Clip에서 키프레임으로 바꾸는 값. 0:Custom  1:Random  2:SourceSpriteColor")]
    private int colorModeAnim = 0; // ✅ 애니메이션 클립에서 수정할 필드(핵심)

    [Header("Tint Gradient (Over Lifetime)")]
    [SerializeField] private Gradient tintGradient;                     // ✅ 알파 포함(페이드도 여기서)
    [SerializeField, Range(0, 765)] private int randomMinRgbSum = 700;   // ✅ RandomTint: R+G+B >= 값

    [Header("Sorting (2D)")]
    [SerializeField] private SortingMode sortingMode = SortingMode.FromSourceWithOffset;
    [SerializeField] private int sortingOrderOffset = -1; // FromSourceWithOffset일 때만 사용
    [SerializeField] private string overrideSortingLayerName = "Default"; // Override일 때 사용
    [SerializeField] private int overrideSortingOrder = 0;               // Override일 때 사용

    [Header("Pooling / Limits")]
    [SerializeField] private int poolSize = 32;
    [SerializeField] private int maxAfterimages = 32;

    [Header("Runtime (ReadOnly)")]
    [SerializeField] private bool capturing;

    // ===== runtime =====
    private Transform poolRoot;
    private float sampleTimer;
    private float remainingActive;

    private readonly Queue<Snapshot> activeQueue = new Queue<Snapshot>();
    private readonly Stack<Snapshot> inactiveStack = new Stack<Snapshot>();

    // ===== Public APIs =====
    public void StartAfterimage()
    {
        capturing = true;
        sampleTimer = 0f;
        remainingActive = activeDuration > 0f ? activeDuration : float.PositiveInfinity;
    }

    public void StartAfterimage(float duration)
    {
        capturing = true;
        sampleTimer = 0f;
        remainingActive = duration > 0f ? duration : float.PositiveInfinity;
    }

    public void StopAfterimage()
    {
        capturing = false;
        remainingActive = 0f;
    }

    private void Awake()
    {
        EnsurePoolRoot();
        WarmPool();
        EnsureTintGradient();
    }

    private void OnValidate()
    {
        if (spriteSources == null || spriteSources.Length != SPRITE_COUNT)
            Array.Resize(ref spriteSources, SPRITE_COUNT);

        if (lineSources == null || lineSources.Length != LINE_COUNT)
            Array.Resize(ref lineSources, LINE_COUNT);

        poolSize = Mathf.Max(1, poolSize);
        maxAfterimages = Mathf.Max(1, maxAfterimages);
        lifetime = Mathf.Max(0.01f, lifetime);
        sampleInterval = Mathf.Max(0f, sampleInterval);

        randomMinRgbSum = Mathf.Clamp(randomMinRgbSum, 0, 765);
        if (string.IsNullOrWhiteSpace(overrideSortingLayerName))
            overrideSortingLayerName = "Default";

        // 애니메이션이 값 이상하게 넣어도 안전하게
        colorModeAnim = Mathf.Clamp(colorModeAnim, 0, 2);

        EnsureTintGradient();
    }

    private void EnsureTintGradient()
    {
        if (tintGradient != null) return;

        tintGradient = new Gradient();
        tintGradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
    }

    private AfterimageColorMode GetCurrentColorMode()
    {
        // ✅ 애니메이션 클립에서 키프레임된 int 값을 모드로 사용
        int v = Mathf.Clamp(colorModeAnim, 0, 2);
        return (AfterimageColorMode)v;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // 1) Active snapshots update
        int n = activeQueue.Count;
        for (int i = 0; i < n; i++)
        {
            Snapshot s = activeQueue.Dequeue();
            if (s.Tick(dt, tintGradient))
                activeQueue.Enqueue(s);
            else
                RecycleSnapshot(s);
        }

        // 2) Capturing update
        if (!capturing) return;

        remainingActive -= dt;
        if (remainingActive <= 0f)
        {
            capturing = false;
            return;
        }

        if (sampleInterval <= 0f)
        {
            CaptureOnce();
            return;
        }

        sampleTimer += dt;
        while (sampleTimer >= sampleInterval)
        {
            sampleTimer -= sampleInterval;
            CaptureOnce();
        }
    }

    private void CaptureOnce()
    {
        EnsurePoolRoot();
        EnsureTintGradient();

        if (activeQueue.Count >= maxAfterimages)
        {
            Snapshot oldest = activeQueue.Dequeue();
            RecycleSnapshot(oldest);
        }

        Snapshot snap = GetSnapshot();
        snap.Activate(lifetime);

        // 잔상 그룹 루트: 이 오브젝트(transform) 월드 트랜스폼 스냅샷
        snap.SetRootFrom(transform);

        // ✅ 스냅샷 단위 모드/랜덤 베이스 확정 (애니메이션 키프레임 반영)
        snap.Mode = GetCurrentColorMode();
        snap.RandomBaseRgb = (snap.Mode == AfterimageColorMode.RandomTint)
            ? GenerateRandomBaseRgbMinSum(randomMinRgbSum)
            : Color.white;

        // --- Sprites (5) ---
        for (int i = 0; i < SPRITE_COUNT; i++)
        {
            SpriteRenderer src = spriteSources[i];
            SpriteRenderer dst = snap.SpriteGhosts[i];

            if (!IsRendererUsable(src) || src.sprite == null)
            {
                dst.enabled = false;
                snap.SpriteSourceColors[i] = Color.clear;
                continue;
            }

            dst.enabled = true;

            // 루트 기준으로 자식 렌더러의 월드 변환을 루트 로컬로 환산하여 고정
            CopyTransformRelativeToRoot(src.transform, dst.transform, snap.RootTr);

            // Visual snapshot
            dst.sprite = src.sprite;
            dst.flipX = src.flipX;
            dst.flipY = src.flipY;
#if UNITY_2020_1_OR_NEWER
            dst.drawMode = src.drawMode;
            dst.size = src.size;
#endif
            // Material share
            dst.sharedMaterial = src.sharedMaterial;

            // Sorting
            ApplySorting(dst, src.sortingLayerID, src.sortingOrder);

            // SourceColor 모드에서 필요(알파 포함)
            snap.SpriteSourceColors[i] = src.color;

            // 초기 색 반영(첫 틱 전에)
            snap.ApplySpriteColorImmediate(i, tintGradient);
        }

        // --- Lines (5) ---
        for (int i = 0; i < LINE_COUNT; i++)
        {
            LineRenderer src = lineSources[i];
            LineRenderer dst = snap.LineGhosts[i];

            if (!IsRendererUsable(src))
            {
                dst.enabled = false;
                snap.LineHasData[i] = false;
                continue;
            }

            dst.enabled = true;

            // Material share
            dst.sharedMaterial = src.sharedMaterial;

            // Copy params
            dst.widthMultiplier = src.widthMultiplier;
            dst.widthCurve = src.widthCurve;

            dst.numCornerVertices = src.numCornerVertices;
            dst.numCapVertices = src.numCapVertices;
            dst.textureMode = src.textureMode;
            dst.alignment = src.alignment;

            ApplySorting(dst, src.sortingLayerID, src.sortingOrder);

            // Positions snapshot
            int count = src.positionCount;
            dst.positionCount = count;

            Vector3[] buf = snap.GetLinePosBuffer(i, count);
            src.GetPositions(buf);

            if (src.useWorldSpace)
            {
                dst.useWorldSpace = true;
                dst.transform.localPosition = Vector3.zero;
                dst.transform.localRotation = Quaternion.identity;
                dst.transform.localScale = Vector3.one;
            }
            else
            {
                for (int p = 0; p < count; p++)
                {
                    Vector3 w = src.transform.TransformPoint(buf[p]);
                    buf[p] = snap.RootTr.InverseTransformPoint(w);
                }

                dst.useWorldSpace = false;
                dst.transform.localPosition = Vector3.zero;
                dst.transform.localRotation = Quaternion.identity;
                dst.transform.localScale = Vector3.one;
            }

            dst.SetPositions(buf);

            // Line 색 정책
            if (snap.Mode == AfterimageColorMode.SourceSpriteColor)
            {
                snap.LineUsesSourceGradient[i] = true;
                snap.SetLineGradientBaseFromSource(i, src.colorGradient);
            }
            else
            {
                snap.LineUsesSourceGradient[i] = false;
                // 초기 반영(첫 틱 전에)
                snap.ApplyLineSolidTint(i, snap.EvaluateTint01(tintGradient, 0f));
            }

            snap.LineHasData[i] = true;
        }

        activeQueue.Enqueue(snap);
    }

    // ===== Pool =====
    private void EnsurePoolRoot()
    {
        if (poolRoot != null) return;

        GameObject go = new GameObject("AfterimagePool");
        go.transform.SetParent(null, false);
        poolRoot = go.transform;
    }

    private void WarmPool()
    {
        for (int i = inactiveStack.Count; i < poolSize; i++)
            inactiveStack.Push(CreateSnapshot(i));
    }

    private Snapshot GetSnapshot()
    {
        if (inactiveStack.Count > 0) return inactiveStack.Pop();
        return CreateSnapshot(inactiveStack.Count + activeQueue.Count);
    }

    private void RecycleSnapshot(Snapshot s)
    {
        s.Deactivate();
        inactiveStack.Push(s);
    }

    private Snapshot CreateSnapshot(int index)
    {
        GameObject root = new GameObject("Afterimage_" + index);
        root.transform.SetParent(poolRoot, false);
        root.SetActive(false);

        Snapshot snap = new Snapshot(root);

        for (int i = 0; i < SPRITE_COUNT; i++)
        {
            GameObject child = new GameObject("SpriteGhost_" + i);
            child.transform.SetParent(root.transform, false);
            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            snap.SpriteGhosts[i] = sr;
        }

        for (int i = 0; i < LINE_COUNT; i++)
        {
            GameObject child = new GameObject("LineGhost_" + i);
            child.transform.SetParent(root.transform, false);
            LineRenderer lr = child.AddComponent<LineRenderer>();
            lr.enabled = false;
            lr.positionCount = 0;
            snap.LineGhosts[i] = lr;

            snap.LineRuntimeGradients[i] = new Gradient();
        }

        return snap;
    }

    // ===== Helpers =====
    private static bool IsRendererUsable(Renderer r)
    {
        return r != null && r.enabled && r.gameObject.activeInHierarchy;
    }

    private void ApplySorting(Renderer dst, int srcLayerId, int srcOrder)
    {
        if (sortingMode == SortingMode.Override)
        {
            dst.sortingLayerName = overrideSortingLayerName;
            dst.sortingOrder = overrideSortingOrder;
            return;
        }

        dst.sortingLayerID = srcLayerId;
        dst.sortingOrder = srcOrder + sortingOrderOffset;
    }

    private static void CopyTransformRelativeToRoot(Transform src, Transform dst, Transform root)
    {
        dst.localPosition = root.InverseTransformPoint(src.position);
        dst.localRotation = Quaternion.Inverse(root.rotation) * src.rotation;

        Vector3 rs = root.lossyScale;
        Vector3 ss = src.lossyScale;

        dst.localScale = new Vector3(
            rs.x != 0f ? ss.x / rs.x : 1f,
            rs.y != 0f ? ss.y / rs.y : 1f,
            rs.z != 0f ? ss.z / rs.z : 1f
        );
    }

    // RandomTint: R+G+B >= minSum 보장(0~255 기준), alpha는 1(알파는 Gradient에서)
    private static Color GenerateRandomBaseRgbMinSum(int minSum)
    {
        int target = Mathf.Clamp(minSum, 0, 765);

        for (int tries = 0; tries < 64; tries++)
        {
            int r = UnityEngine.Random.Range(0, 256);
            int g = UnityEngine.Random.Range(0, 256);
            int b = UnityEngine.Random.Range(0, 256);
            if (r + g + b >= target)
                return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }

        int rr = UnityEngine.Random.Range(0, 256);
        int gg = UnityEngine.Random.Range(0, 256);
        int bb = UnityEngine.Random.Range(0, 256);

        int sum = rr + gg + bb;
        int deficit = target - sum;
        if (deficit > 0)
        {
            int add = Mathf.Min(deficit, 255 - rr); rr += add; deficit -= add;
            add = Mathf.Min(deficit, 255 - gg); gg += add; deficit -= add;
            add = Mathf.Min(deficit, 255 - bb); bb += add; deficit -= add;
        }

        return new Color(rr / 255f, gg / 255f, bb / 255f, 1f);
    }

    private static Color MultiplyRgbPreserveAlpha(Color a, Color rgbMul)
    {
        return new Color(a.r * rgbMul.r, a.g * rgbMul.g, a.b * rgbMul.b, a.a);
    }

    // ===== Snapshot =====
    private sealed class Snapshot
    {
        public readonly GameObject Root;
        public Transform RootTr => Root.transform;

        public AfterimageColorMode Mode;
        public Color RandomBaseRgb = Color.white; // RandomTint에서만 사용 (alpha=1)

        public readonly SpriteRenderer[] SpriteGhosts = new SpriteRenderer[SPRITE_COUNT];
        public readonly LineRenderer[] LineGhosts = new LineRenderer[LINE_COUNT];

        public readonly Color[] SpriteSourceColors = new Color[SPRITE_COUNT]; // SourceSpriteColor 모드용(알파 포함)

        public readonly bool[] LineHasData = new bool[LINE_COUNT];
        public readonly bool[] LineUsesSourceGradient = new bool[LINE_COUNT];

        private readonly Vector3[][] linePosBuffers = new Vector3[LINE_COUNT][];

        // Source 라인 그라디언트 베이스(색/알파) + 런타임 알파 키
        private readonly GradientColorKey[][] baseColorKeys = new GradientColorKey[LINE_COUNT][];
        private readonly GradientAlphaKey[][] baseAlphaKeys = new GradientAlphaKey[LINE_COUNT][];
        private readonly GradientAlphaKey[][] runtimeAlphaKeys = new GradientAlphaKey[LINE_COUNT][];

        // Solid(시간 틴트) 라인 키(재사용)
        private readonly GradientColorKey[][] solidColorKeys = new GradientColorKey[LINE_COUNT][];
        private readonly GradientAlphaKey[][] solidAlphaKeys = new GradientAlphaKey[LINE_COUNT][];

        public readonly Gradient[] LineRuntimeGradients = new Gradient[LINE_COUNT];

        private float age;
        private float life;

        public Snapshot(GameObject root)
        {
            Root = root;

            for (int i = 0; i < LINE_COUNT; i++)
            {
                solidColorKeys[i] = new GradientColorKey[2];
                solidAlphaKeys[i] = new GradientAlphaKey[2];
            }
        }

        public void Activate(float lifetime)
        {
            age = 0f;
            life = Mathf.Max(0.01f, lifetime);
            Root.SetActive(true);
        }

        public void SetRootFrom(Transform srcRoot)
        {
            RootTr.SetPositionAndRotation(srcRoot.position, srcRoot.rotation);
            RootTr.localScale = srcRoot.lossyScale;
        }

        public void Deactivate()
        {
            Root.SetActive(false);

            for (int i = 0; i < SPRITE_COUNT; i++)
                if (SpriteGhosts[i] != null) SpriteGhosts[i].enabled = false;

            for (int i = 0; i < LINE_COUNT; i++)
            {
                if (LineGhosts[i] != null)
                {
                    LineGhosts[i].enabled = false;
                    LineGhosts[i].positionCount = 0;
                }
                LineHasData[i] = false;
                LineUsesSourceGradient[i] = false;
            }
        }

        public bool Tick(float dt, Gradient tintGradient)
        {
            age += dt;
            float t01 = Mathf.Clamp01(age / life);

            // 현재 틴트(시간 기반)
            Color tintNow = EvaluateTint01(tintGradient, t01);
            float alphaMul = tintNow.a;

            // Sprites
            for (int i = 0; i < SPRITE_COUNT; i++)
            {
                SpriteRenderer sr = SpriteGhosts[i];
                if (sr == null || !sr.enabled) continue;

                if (Mode == AfterimageColorMode.SourceSpriteColor)
                {
                    Color baseCol = SpriteSourceColors[i];
                    baseCol.a = baseCol.a * alphaMul;
                    sr.color = baseCol;
                }
                else
                {
                    sr.color = tintNow;
                }
            }

            // Lines
            for (int i = 0; i < LINE_COUNT; i++)
            {
                LineRenderer lr = LineGhosts[i];
                if (lr == null || !lr.enabled || !LineHasData[i]) continue;

                if (LineUsesSourceGradient[i])
                    ApplyLineSourceGradientWithAlphaMul(i, alphaMul);
                else
                    ApplyLineSolidTint(i, tintNow);
            }

            return age < life;
        }

        public Color EvaluateTint01(Gradient tintGradient, float t01)
        {
            Color g = tintGradient != null ? tintGradient.Evaluate(t01) : new Color(1f, 1f, 1f, 1f - t01);

            if (Mode == AfterimageColorMode.RandomTint)
                return MultiplyRgbPreserveAlpha(g, RandomBaseRgb);

            return g;
        }

        public void ApplySpriteColorImmediate(int spriteIndex, Gradient tintGradient)
        {
            SpriteRenderer sr = SpriteGhosts[spriteIndex];
            if (sr == null || !sr.enabled) return;

            Color tint0 = EvaluateTint01(tintGradient, 0f);
            if (Mode == AfterimageColorMode.SourceSpriteColor)
            {
                Color baseCol = SpriteSourceColors[spriteIndex];
                baseCol.a = baseCol.a * tint0.a;
                sr.color = baseCol;
            }
            else
            {
                sr.color = tint0;
            }
        }

        public Vector3[] GetLinePosBuffer(int lineIndex, int needed)
        {
            Vector3[] buf = linePosBuffers[lineIndex];
            if (buf == null || buf.Length != needed)
                buf = linePosBuffers[lineIndex] = new Vector3[needed];
            return buf;
        }

        public void SetLineGradientBaseFromSource(int lineIndex, Gradient src)
        {
            if (src == null)
            {
                baseColorKeys[lineIndex] = new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                };
                baseAlphaKeys[lineIndex] = new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                };
            }
            else
            {
                var cks = src.colorKeys;
                var aks = src.alphaKeys;

                baseColorKeys[lineIndex] = new GradientColorKey[cks.Length];
                baseAlphaKeys[lineIndex] = new GradientAlphaKey[aks.Length];

                Array.Copy(cks, baseColorKeys[lineIndex], cks.Length);
                Array.Copy(aks, baseAlphaKeys[lineIndex], aks.Length);
            }

            runtimeAlphaKeys[lineIndex] = new GradientAlphaKey[baseAlphaKeys[lineIndex].Length];
        }

        private void ApplyLineSourceGradientWithAlphaMul(int lineIndex, float alphaMul)
        {
            GradientColorKey[] cks = baseColorKeys[lineIndex];
            GradientAlphaKey[] aksBase = baseAlphaKeys[lineIndex];
            GradientAlphaKey[] aksRun = runtimeAlphaKeys[lineIndex];
            if (cks == null || aksBase == null || aksRun == null) return;

            for (int k = 0; k < aksBase.Length; k++)
            {
                GradientAlphaKey ak = aksBase[k];
                ak.alpha = aksBase[k].alpha * alphaMul;
                aksRun[k] = ak;
            }

            Gradient g = LineRuntimeGradients[lineIndex];
            g.SetKeys(cks, aksRun);
            LineGhosts[lineIndex].colorGradient = g;
        }

        public void ApplyLineSolidTint(int lineIndex, Color tint)
        {
            solidColorKeys[lineIndex][0] = new GradientColorKey(new Color(tint.r, tint.g, tint.b, 1f), 0f);
            solidColorKeys[lineIndex][1] = new GradientColorKey(new Color(tint.r, tint.g, tint.b, 1f), 1f);

            solidAlphaKeys[lineIndex][0] = new GradientAlphaKey(tint.a, 0f);
            solidAlphaKeys[lineIndex][1] = new GradientAlphaKey(tint.a, 1f);

            Gradient g = LineRuntimeGradients[lineIndex];
            g.SetKeys(solidColorKeys[lineIndex], solidAlphaKeys[lineIndex]);
            LineGhosts[lineIndex].colorGradient = g;
        }

        private static Color MultiplyRgbPreserveAlpha(Color a, Color rgbMul)
        {
            return new Color(a.r * rgbMul.r, a.g * rgbMul.g, a.b * rgbMul.b, a.a);
        }
    }
}
