using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Stickman rig using many sub-points + distance constraints (PBD-ish).
/// Edit mode preview enabled via [ExecuteAlways].
///
/// Head change (IMPORTANT):
/// - DO NOT force headSprite transform every frame (breaks Animator).
/// - Rig drives headAttach (neck pivot). Put headSprite as a child of headAttach,
///   animate headSprite locally (localPosition/localRotation/localScale).
/// </summary>
[ExecuteAlways]
public class StickmanPBDRig : MonoBehaviour
{
    [Header("Edit Mode Preview")]
    public bool previewInEditMode = true;
    [Range(1, 32)] public int previewIterations = 8;
    public bool autoRebuildOnValidate = true;

    [Header("Anchors (required)")]
    public Transform spineTopAnchor;
    public Transform spineBottomAnchor;

    [Header("Targets (optional)")]
    public Transform leftHandTarget;
    public Transform rightHandTarget;
    public Transform leftFootTarget;
    public Transform rightFootTarget;

    [Header("Poles (optional, recommended)")]
    public Transform leftElbowPole;
    public Transform rightElbowPole;
    public Transform leftKneePole;
    public Transform rightKneePole;

    [Header("Head (Animator-friendly)")]
    [Tooltip("Neck attachment transform driven by the rig. Put headSprite as a CHILD of this and animate headSprite locally.")]
    public Transform headAttach;

    [Tooltip("Optional: Your head sprite object (NOT driven directly by default).")]
    public Transform headSprite;

    [Tooltip("Usually ZERO if the head sprite pivot is correct. Applied to head attach world position.")]
    public Vector2 headAttachWorldOffset = Vector2.zero;

    [Tooltip("If true, headAttach is slightly 'soft' by following an internal head node. If false, headAttach sticks to SpineTop.")]
    public bool headUseSolvedNode = false;

    [Range(0f, 1f)]
    [Tooltip("How strongly the internal head node follows SpineTop (only used if headUseSolvedNode=true).")]
    public float headFollow = 1.0f;

    [Tooltip("If you REALLY want the old behavior (will override Animator), enable this.")]
    public bool driveHeadSpriteDirectly = false;

    [Header("Offsets from spine")]
    public float shoulderOffsetX = 0.25f; // left=-X, right=+X from SpineTop
    public float hipOffsetX = 0.20f;      // left=-X, right=+X from SpineBottom

    [Header("Lengths")]
    public float upperArmLength = 0.55f;
    public float lowerArmLength = 0.55f;
    public float upperLegLength = 0.70f;
    public float lowerLegLength = 0.70f;

    [Header("Sub-points (more = smoother, also more jelly if too high)")]
    [Range(1, 32)] public int upperArmSegments = 6;
    [Range(1, 32)] public int lowerArmSegments = 6;
    [Range(1, 32)] public int upperLegSegments = 7;
    [Range(1, 32)] public int lowerLegSegments = 7;

    [Header("Solver")]
    [Range(1, 64)] public int iterations = 16;

    [Range(0f, 1f)]
    [Tooltip("How strongly shoulder roots follow spineTop+offset per iteration. 1 = pinned, 0 = free")]
    public float shoulderFollow = 1.0f;

    [Range(0f, 1f)]
    [Tooltip("How strongly hip roots follow spineBottom+offset per iteration. 1 = pinned, 0 = free")]
    public float hipFollow = 1.0f;

    [Range(0f, 1f)]
    [Tooltip("How strongly hands follow their targets per iteration.")]
    public float handTargetFollow = 0.85f;

    [Range(0f, 1f)]
    [Tooltip("How strongly feet follow their targets per iteration.")]
    public float footTargetFollow = 0.85f;

    [Range(0f, 1f)]
    [Tooltip("How strongly elbows/knees are pulled toward poles per iteration.")]
    public float poleFollow = 0.20f;

    [Header("Debug draw")]
    public bool drawGizmos = true;
    public float gizmoPointRadius = 0.02f;

    [Header("Line Renderers (optional)")]
    public LineRenderer spineLine;
    public LineRenderer leftArmLine;
    public LineRenderer rightArmLine;
    public LineRenderer leftLegLine;
    public LineRenderer rightLegLine;

    [Header("Line Renderer defaults (if missing)")]
    public bool autoAssignLineMaterialIfMissing = true;
    public float defaultLineWidth = 0.05f;

    // ===== Internal: Node storage =====
    private readonly List<Vector2> _p = new();
    private readonly List<float> _invMass = new();
    private readonly List<(int a, int b, float restLen)> _dist = new();

    // Indices
    private int _spineTop, _spineBottom, _head;
    private int _lShoulder, _rShoulder, _lHip, _rHip;

    private int[] _lArmChain, _rArmChain, _lLegChain, _rLegChain;
    private int _lElbowIndex, _rElbowIndex, _lKneeIndex, _rKneeIndex;

    private bool _built;

    // 길이와 선 굵기는 크기 1인 캐릭터 기준이다. 상점 미리보기는 UI 안에 그려져서
    // 크기가 해상도와 카메라 확대에 따라 달라지므로, 같은 비율로 맞춰야 모양이 유지된다.
    private float _scale = 1f;

    void OnEnable()
    {
        _built = false;
        TryBuildIfPossible();
#if UNITY_EDITOR
        SceneView.RepaintAll();
#endif
    }

    void OnValidate()
    {
        if (!autoRebuildOnValidate) return;
        _built = false;
#if UNITY_EDITOR
        SceneView.RepaintAll();
#endif
    }

    void LateUpdate()
    {
        if (!Application.isPlaying && !previewInEditMode) return;
        if (!spineTopAnchor || !spineBottomAnchor) return;

        if (!_built)
        {
            TryBuildIfPossible();
            if (!_built) return;
        }

        FitToScale();

        int iters = Application.isPlaying ? iterations : Mathf.Max(1, previewIterations);

        Vector2 spineTopPos = spineTopAnchor.position;
        Vector2 spineBottomPos = spineBottomAnchor.position;

        // desired positions
        Vector2 headAttachPos = spineTopPos + headAttachWorldOffset * _scale;

        Vector2 lShoulderPos = spineTopPos + Vector2.left * (shoulderOffsetX * _scale);
        Vector2 rShoulderPos = spineTopPos + Vector2.right * (shoulderOffsetX * _scale);

        Vector2 lHipPos = spineBottomPos + Vector2.left * (hipOffsetX * _scale);
        Vector2 rHipPos = spineBottomPos + Vector2.right * (hipOffsetX * _scale);

        // hard pin spine nodes
        _p[_spineTop] = spineTopPos;
        _p[_spineBottom] = spineBottomPos;

        for (int it = 0; it < iters; it++)
        {
            _p[_spineTop] = spineTopPos;
            _p[_spineBottom] = spineBottomPos;

            // weak glue (your "약한 IK 연결")
            SoftFollow(_lShoulder, lShoulderPos, shoulderFollow);
            SoftFollow(_rShoulder, rShoulderPos, shoulderFollow);
            SoftFollow(_lHip, lHipPos, hipFollow);
            SoftFollow(_rHip, rHipPos, hipFollow);

            // head pivot node
            if (headUseSolvedNode)
                SoftFollow(_head, headAttachPos, headFollow);
            else
                _p[_head] = headAttachPos;

            // limb ends to targets
            if (leftHandTarget) SoftFollow(_lArmChain[^1], leftHandTarget.position, handTargetFollow);
            if (rightHandTarget) SoftFollow(_rArmChain[^1], rightHandTarget.position, handTargetFollow);
            if (leftFootTarget) SoftFollow(_lLegChain[^1], leftFootTarget.position, footTargetFollow);
            if (rightFootTarget) SoftFollow(_rLegChain[^1], rightFootTarget.position, footTargetFollow);

            // poles
            if (leftElbowPole) SoftFollow(_lArmChain[_lElbowIndex], leftElbowPole.position, poleFollow);
            if (rightElbowPole) SoftFollow(_rArmChain[_rElbowIndex], rightElbowPole.position, poleFollow);
            if (leftKneePole) SoftFollow(_lLegChain[_lKneeIndex], leftKneePole.position, poleFollow);
            if (rightKneePole) SoftFollow(_rLegChain[_rKneeIndex], rightKneePole.position, poleFollow);

            SolveAllDistances();
        }

        // Apply head attachment (Animator-friendly)
        Vector3 headWorld = ToV3(_p[_head]);

        if (headAttach)
            headAttach.position = headWorld;

        // Legacy mode: DO NOT use if you want animations.
        if (driveHeadSpriteDirectly && headSprite)
            headSprite.position = headWorld;

        UpdateLines();

#if UNITY_EDITOR
        if (!Application.isPlaying)
            SceneView.RepaintAll();
#endif
    }

    // ===== Build =====
    private void TryBuildIfPossible()
    {
        if (!spineTopAnchor || !spineBottomAnchor)
        {
            _built = false;
            return;
        }
        BuildRig();
    }

    private void BuildRig()
    {
        _p.Clear();
        _invMass.Clear();
        _dist.Clear();
        _scale = WorldScale();

        Vector2 spineTopPos = spineTopAnchor.position;
        Vector2 spineBottomPos = spineBottomAnchor.position;

        // core pinned spine nodes
        _spineTop = AddNode(spineTopPos, pinned: true);
        _spineBottom = AddNode(spineBottomPos, pinned: true);

        // head attach pivot node (not pinned; can be soft)
        _head = AddNode(spineTopPos + headAttachWorldOffset * _scale, pinned: false);

        // shoulders/hips roots
        _lShoulder = AddNode(spineTopPos + Vector2.left * (shoulderOffsetX * _scale), pinned: false);
        _rShoulder = AddNode(spineTopPos + Vector2.right * (shoulderOffsetX * _scale), pinned: false);
        _lHip = AddNode(spineBottomPos + Vector2.left * (hipOffsetX * _scale), pinned: false);
        _rHip = AddNode(spineBottomPos + Vector2.right * (hipOffsetX * _scale), pinned: false);

        // cohesion glue constraints (helps when follow < 1)
        AddDistance(_spineTop, _lShoulder, Mathf.Abs(shoulderOffsetX));
        AddDistance(_spineTop, _rShoulder, Mathf.Abs(shoulderOffsetX));
        AddDistance(_spineBottom, _lHip, Mathf.Abs(hipOffsetX));
        AddDistance(_spineBottom, _rHip, Mathf.Abs(hipOffsetX));

        // limbs
        _lArmChain = CreateLimbChain(_lShoulder, Vector2.left,
            upperArmLength, upperArmSegments,
            lowerArmLength, lowerArmSegments,
            out _lElbowIndex);

        _rArmChain = CreateLimbChain(_rShoulder, Vector2.right,
            upperArmLength, upperArmSegments,
            lowerArmLength, lowerArmSegments,
            out _rElbowIndex);

        _lLegChain = CreateLimbChain(_lHip, Vector2.down,
            upperLegLength, upperLegSegments,
            lowerLegLength, lowerLegSegments,
            out _lKneeIndex);

        _rLegChain = CreateLimbChain(_rHip, Vector2.down,
            upperLegLength, upperLegSegments,
            lowerLegLength, lowerLegSegments,
            out _rKneeIndex);

        // setup lines
        SetupLine(spineLine, 2);
        SetupLine(leftArmLine, _lArmChain.Length);
        SetupLine(rightArmLine, _rArmChain.Length);
        SetupLine(leftLegLine, _lLegChain.Length);
        SetupLine(rightLegLine, _rLegChain.Length);

        _built = true;
    }

    private int AddNode(Vector2 pos, bool pinned)
    {
        int idx = _p.Count;
        _p.Add(pos);
        _invMass.Add(pinned ? 0f : 1f);
        return idx;
    }

    private void AddDistance(int a, int b, float restLen)
    {
        _dist.Add((a, b, Mathf.Max(0.0001f, restLen)));
    }

    private int[] CreateLimbChain(
        int rootIdx,
        Vector2 dir,
        float upperLen, int upperSeg,
        float lowerLen, int lowerSeg,
        out int jointIndex)
    {
        dir = dir.sqrMagnitude < 1e-6f ? Vector2.right : dir.normalized;

        upperSeg = Mathf.Max(1, upperSeg);
        lowerSeg = Mathf.Max(1, lowerSeg);

        int totalSeg = upperSeg + lowerSeg;
        int totalPoints = totalSeg + 1;

        int[] chain = new int[totalPoints];
        chain[0] = rootIdx;

        Vector2 cur = _p[rootIdx];

        float upperStep = upperLen / upperSeg;
        float lowerStep = lowerLen / lowerSeg;

        // upper
        for (int i = 1; i <= upperSeg; i++)
        {
            cur += dir * (upperStep * _scale);
            chain[i] = AddNode(cur, pinned: false);
            AddDistance(chain[i - 1], chain[i], upperStep);
        }

        jointIndex = Mathf.Clamp(upperSeg, 1, chain.Length - 2);

        // lower
        for (int i = upperSeg + 1; i <= totalSeg; i++)
        {
            cur += dir * (lowerStep * _scale);
            chain[i] = AddNode(cur, pinned: false);
            AddDistance(chain[i - 1], chain[i], lowerStep);
        }

        return chain;
    }

    // ===== Solve =====
    private void SolveAllDistances()
    {
        for (int i = 0; i < _dist.Count; i++)
        {
            var (aIdx, bIdx, restLen) = _dist[i];

            Vector2 a = _p[aIdx];
            Vector2 b = _p[bIdx];

            float wA = _invMass[aIdx];
            float wB = _invMass[bIdx];
            float wSum = wA + wB;
            if (wSum <= 1e-6f) continue;

            Vector2 d = b - a;
            float len = d.magnitude;
            if (len <= 1e-6f) continue;

            float C = (len - restLen * _scale);
            Vector2 n = d / len;

            Vector2 corr = (C / wSum) * n;

            a += wA * corr;
            b -= wB * corr;

            _p[aIdx] = a;
            _p[bIdx] = b;
        }
    }

    private void SoftFollow(int idx, Vector2 target, float strength)
    {
        if (strength <= 0f) return;

        if (_invMass[idx] <= 1e-6f)
        {
            _p[idx] = target;
            return;
        }

        _p[idx] = Vector2.Lerp(_p[idx], target, strength);
    }

    // ===== Render =====
    private void SetupLine(LineRenderer lr, int count)
    {
        if (!lr) return;

        lr.useWorldSpace = true;
        lr.positionCount = Mathf.Max(0, count);

        if (autoAssignLineMaterialIfMissing && lr.sharedMaterial == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
                lr.sharedMaterial = new Material(shader);
        }

        ApplyLineWidth(lr);
    }

    private void ApplyLineWidth(LineRenderer lr)
    {
        if (lr && defaultLineWidth > 0f)
            lr.widthMultiplier = defaultLineWidth * _scale;
    }

    // ===== Scale =====
    private float WorldScale()
    {
        // 좌우 반전은 x 로 하므로 y 를 크기로 본다.
        return Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
    }

    // 크기가 바뀌면 지난 프레임의 자세를 새 크기로 옮긴 뒤 이어서 푼다.
    private void FitToScale()
    {
        float scale = WorldScale();
        if (Mathf.Approximately(scale, _scale)) return;

        Vector2 oldTop = _p[_spineTop];
        Vector2 newTop = spineTopAnchor.position;
        float ratio = scale / _scale;
        for (int i = 0; i < _p.Count; i++)
            _p[i] = newTop + (_p[i] - oldTop) * ratio;

        _scale = scale;
        ApplyLineWidth(spineLine);
        ApplyLineWidth(leftArmLine);
        ApplyLineWidth(rightArmLine);
        ApplyLineWidth(leftLegLine);
        ApplyLineWidth(rightLegLine);
    }

    private void UpdateLines()
    {
        if (spineLine)
        {
            spineLine.positionCount = 2;
            spineLine.SetPosition(0, ToV3(_p[_spineBottom]));
            spineLine.SetPosition(1, ToV3(_p[_spineTop]));
        }

        UpdateChainLine(leftArmLine, _lArmChain);
        UpdateChainLine(rightArmLine, _rArmChain);
        UpdateChainLine(leftLegLine, _lLegChain);
        UpdateChainLine(rightLegLine, _rLegChain);
    }

    private void UpdateChainLine(LineRenderer lr, int[] chain)
    {
        if (!lr || chain == null || chain.Length == 0) return;

        lr.positionCount = chain.Length;
        for (int i = 0; i < chain.Length; i++)
            lr.SetPosition(i, ToV3(_p[chain[i]]));
    }

    private Vector3 ToV3(Vector2 v) => new Vector3(v.x, v.y, 0f);

    // ===== Gizmos =====
    private void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        DrawMarker(spineBottomAnchor, Color.yellow);
        DrawMarker(spineTopAnchor, Color.yellow);

        DrawMarker(leftHandTarget, Color.cyan);
        DrawMarker(rightHandTarget, Color.cyan);
        DrawMarker(leftFootTarget, Color.cyan);
        DrawMarker(rightFootTarget, Color.cyan);

        DrawMarker(leftElbowPole, Color.magenta);
        DrawMarker(rightElbowPole, Color.magenta);
        DrawMarker(leftKneePole, Color.magenta);
        DrawMarker(rightKneePole, Color.magenta);

        if (headAttach) DrawMarker(headAttach, new Color(1f, 0.6f, 0.2f, 1f));

        if (!_built) return;

        Gizmos.color = Color.white;
        float r = gizmoPointRadius;
        for (int i = 0; i < _p.Count; i++)
            Gizmos.DrawSphere(ToV3(_p[i]), r);

        Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
        for (int i = 0; i < _dist.Count; i++)
        {
            var c = _dist[i];
            Gizmos.DrawLine(ToV3(_p[c.a]), ToV3(_p[c.b]));
        }
    }

    private void DrawMarker(Transform t, Color c)
    {
        if (!t) return;
        Gizmos.color = c;
        Gizmos.DrawWireSphere(t.position, gizmoPointRadius * 2f);
    }
}
