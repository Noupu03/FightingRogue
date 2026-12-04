using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
public class AudioGroupAlphaEqualizer : MonoBehaviour
{
    [Header("Audio Group")]
    [SerializeField] private AudioMixerGroup targetGroup;
    [SerializeField] private bool autoFindSources = true;

    [Tooltip("autoFindSources가 꺼져있을 때 직접 넣어주세요. (단, 이 컴포넌트는 '첫 번째 소스'만 사용합니다)")]
    [SerializeField] private List<AudioSource> sources = new();

    [Header("Sprite Renderers (apply alpha/scale)")]
    [SerializeField] private List<SpriteRenderer> targets = new();

    [Header("Alpha Clip (0~255)")]
    [SerializeField, Range(0, 255)] private int minAlpha = 0;
    [SerializeField, Range(0, 255)] private int maxAlpha = 150;

    [Header("Scale (Optional)")]
    [SerializeField] private bool enableScale = true;

    [Tooltip("각 타겟의 '기준 스케일'에 곱해질 최소 배율")]
    [SerializeField] private Vector3 minScaleMultiplier = Vector3.one;

    [Tooltip("각 타겟의 '기준 스케일'에 곱해질 최대 배율")]
    [SerializeField] private Vector3 maxScaleMultiplier = new Vector3(1.15f, 1.15f, 1f);

    [Tooltip("타겟에 원래 걸려있던 localScale을 기준 스케일로 캐시해서 그 값에 배율을 곱합니다.")]
    [SerializeField] private bool useInitialScaleAsBase = true;

    [Header("Tuning")]
    [SerializeField, Min(64)] private int sampleSize = 256;
    [SerializeField, Min(0f)] private float sensitivity = 40f;
    [SerializeField, Range(0f, 0.2f)] private float noiseGate = 0.01f;
    [SerializeField, Min(0.001f)] private float updateInterval = 0.02f;
    [SerializeField, Range(0.001f, 1f)] private float attack = 0.03f;
    [SerializeField, Range(0.001f, 2f)] private float release = 0.12f;

    [Header("Playlist (Single AudioSource)")]
    [Tooltip("재생목록(랜덤 셔플)로 사용할 AudioClip들. '목록 전체'를 한 번씩 재생한 뒤 다시 셔플 반복합니다.")]
    [SerializeField] private List<AudioClip> clipsToSpawn = new();

    [Tooltip("true면 OnEnable 시점에 단일 AudioSource를 자동 생성/확보합니다.")]
    [SerializeField] private bool spawnOnEnable = false;

    [Tooltip("생성된 AudioSource가 붙을 부모 Transform. 비워두면 이 오브젝트 아래에 생성됩니다.")]
    [SerializeField] private Transform spawnRoot;

    [Tooltip("활성화(OnEnable) 시 재생목록을 즉시 시작할지.")]
    [SerializeField] private bool playOnSpawn = true;

    [SerializeField, Range(0f, 1f)] private float spawnedVolume = 1f;
    [SerializeField, Range(-3f, 3f)] private float spawnedPitch = 1f;

    [Tooltip("0=2D, 1=3D")]
    [SerializeField, Range(0f, 1f)] private float spawnedSpatialBlend = 0f;

    [Tooltip("비활성화(OnDisable)될 때 '이 컴포넌트가 생성한' AudioSource를 정리할지.")]
    [SerializeField] private bool destroySpawnedOnDisable = false;

    private float[] _buffer;
    private float _smoothed01;
    private float _timer;

    // 스케일 기준값 캐시(타겟별 원본 localScale)
    private Vector3[] _baseScales;

    // === 단일 소스 + 재생목록 상태 ===
    private AudioSource _playlistSource;
    private bool _spawnedByThis;

    private readonly List<int> _shuffleBag = new();
    private int _bagCursor = 0;
    private int _lastClipIndex = -1;

    private void OnEnable()
    {
        AllocateBuffer();
        ClampAlphaRange();
        CacheBaseScalesIfNeeded(force: true);

        if (spawnOnEnable)
            EnsureSingleSource();

        if (autoFindSources)
            RefreshSources();

        // 재생목록 자동 시작
        if (playOnSpawn)
            StartPlaylistIfPossible(forcePickNew: false);
    }

    private void OnDisable()
    {
        if (destroySpawnedOnDisable)
            ClearSpawnedSource();
    }

    private void OnValidate()
    {
        if (sampleSize < 64) sampleSize = 64;
        if (sampleSize > 8192) sampleSize = 8192;

        AllocateBuffer();
        ClampAlphaRange();

        // 인스펙터에서 targets 수정 시 캐시가 꼬일 수 있어 자동 갱신
        CacheBaseScalesIfNeeded(force: true);
    }

    private void AllocateBuffer()
    {
        if (_buffer == null || _buffer.Length != sampleSize)
            _buffer = new float[sampleSize];
    }

    private void ClampAlphaRange()
    {
        if (maxAlpha < minAlpha) maxAlpha = minAlpha;
    }

    private void CacheBaseScalesIfNeeded(bool force)
    {
        if (!useInitialScaleAsBase) return;

        int count = (targets != null) ? targets.Count : 0;
        if (!force && _baseScales != null && _baseScales.Length == count) return;

        _baseScales = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            var sr = targets[i];
            _baseScales[i] = sr ? sr.transform.localScale : Vector3.one;
        }
    }

    // =========================
    // Source 관리 (단일 유지)
    // =========================

    [ContextMenu("Refresh Sources (by AudioMixerGroup)")]
    public void RefreshSources()
    {
        // 단일 소스 정책:
        // 1) _playlistSource가 있으면 그것을 최우선
        // 2) sources[0]이 있으면 그것을 사용
        // 3) targetGroup으로 라우팅된 아무 AudioSource나 하나를 찾음

        AudioSource chosen = null;

        if (_playlistSource)
        {
            chosen = _playlistSource;
        }
        else if (sources != null && sources.Count > 0 && sources[0])
        {
            chosen = sources[0];
        }
        else if (targetGroup != null)
        {
#if UNITY_2023_1_OR_NEWER
            var all = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var all = FindObjectsOfType<AudioSource>(true);
#endif
            for (int i = 0; i < all.Length; i++)
            {
                var src = all[i];
                if (!src) continue;
                if (src.outputAudioMixerGroup == targetGroup)
                {
                    chosen = src;
                    break;
                }
            }
        }

        sources.Clear();
        if (chosen)
        {
            sources.Add(chosen);
            _playlistSource = chosen;
        }
    }

    public void RegisterSource(AudioSource src)
    {
        if (!src) return;
        sources.Clear();
        sources.Add(src);
        _playlistSource = src;

        if (targetGroup != null)
            _playlistSource.outputAudioMixerGroup = targetGroup;
    }

    public void UnregisterSource(AudioSource src)
    {
        if (!src) return;
        if (sources != null && sources.Count > 0 && sources[0] == src)
            sources.Clear();

        if (_playlistSource == src)
            _playlistSource = null;
    }

    private AudioSource GetPrimarySource()
    {
        if (_playlistSource) return _playlistSource;
        if (sources != null && sources.Count > 0) return sources[0];
        return null;
    }

    private void EnsureSingleSource()
    {
        // 이미 확보돼 있으면 끝
        if (GetPrimarySource()) return;

        Transform root = spawnRoot ? spawnRoot : transform;

        var go = new GameObject("EQ_AudioSource_Single");
        go.transform.SetParent(root, false);

        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false; // 재생목록 진행을 위해 항상 false
        src.volume = spawnedVolume;
        src.pitch = spawnedPitch;
        src.spatialBlend = spawnedSpatialBlend;

        if (targetGroup != null)
            src.outputAudioMixerGroup = targetGroup;

        _playlistSource = src;
        sources.Clear();
        sources.Add(src);

        _spawnedByThis = true;
    }

    public void ClearSpawnedSource()
    {
        if (!_spawnedByThis) return;

        if (_playlistSource)
            Destroy(_playlistSource.gameObject);

        _playlistSource = null;
        sources.Clear();

        _spawnedByThis = false;
        _shuffleBag.Clear();
        _bagCursor = 0;
        _lastClipIndex = -1;
    }

    // =========================
    // 재생목록(랜덤 셔플) 로직
    // =========================

    private bool HasPlaylist()
    {
        if (clipsToSpawn == null) return false;
        for (int i = 0; i < clipsToSpawn.Count; i++)
            if (clipsToSpawn[i]) return true;
        return false;
    }

    private void RebuildShuffleBag()
    {
        _shuffleBag.Clear();
        _bagCursor = 0;

        if (clipsToSpawn == null) return;

        // null 클립은 제외
        for (int i = 0; i < clipsToSpawn.Count; i++)
        {
            if (clipsToSpawn[i])
                _shuffleBag.Add(i);
        }

        // Fisher-Yates shuffle
        for (int i = _shuffleBag.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (_shuffleBag[i], _shuffleBag[j]) = (_shuffleBag[j], _shuffleBag[i]);
        }

        // 사이클 경계에서 같은 곡 연속 재생 방지(가능한 경우)
        if (_shuffleBag.Count > 1 && _shuffleBag[0] == _lastClipIndex)
            (_shuffleBag[0], _shuffleBag[1]) = (_shuffleBag[1], _shuffleBag[0]);
    }

    private bool TryGetNextClip(out AudioClip clip, out int clipIndex)
    {
        clip = null;
        clipIndex = -1;

        if (!HasPlaylist())
            return false;

        // bag 소진 시 재구성
        if (_bagCursor >= _shuffleBag.Count)
            RebuildShuffleBag();

        // 그래도 비었으면 실패
        if (_shuffleBag.Count == 0)
            return false;

        // (런타임 중 리스트가 바뀌는 경우) 인덱스 유효성 방어
        for (int safety = 0; safety < _shuffleBag.Count; safety++)
        {
            if (_bagCursor >= _shuffleBag.Count)
                RebuildShuffleBag();

            if (_shuffleBag.Count == 0)
                return false;

            int idx = _shuffleBag[_bagCursor++];
            if (clipsToSpawn == null || idx < 0 || idx >= clipsToSpawn.Count)
            {
                RebuildShuffleBag();
                continue;
            }

            var c = clipsToSpawn[idx];
            if (!c) continue;

            clip = c;
            clipIndex = idx;
            return true;
        }

        return false;
    }

    private void StartPlaylistIfPossible(bool forcePickNew)
    {
        if (!HasPlaylist())
            return;

        var src = GetPrimarySource();
        if (!src)
        {
            // spawnOnEnable이 꺼져있고, sources도 비어있으면 여기서 아무것도 못 함
            return;
        }

        if (targetGroup != null)
            src.outputAudioMixerGroup = targetGroup;

        // 강제로 새 곡을 뽑거나, 현재 클립이 없으면 시작
        if (forcePickNew || src.clip == null)
            PlayNext(src);
        else if (!src.isPlaying)
            src.Play();
    }

    private void PlayNext(AudioSource src)
    {
        if (!src) return;

        if (!TryGetNextClip(out var next, out var idx))
            return;

        src.loop = false; // 재생목록 진행을 위해 강제
        src.clip = next;
        src.time = 0f;
        src.Play();

        _lastClipIndex = idx;
    }

    private void TickPlaylist()
    {
        if (!HasPlaylist())
            return;

        var src = GetPrimarySource();
        if (!src)
            return;

        // 재생이 끝났으면 다음 곡
        if (!src.isPlaying)
        {
            // 처음 시작 상태면 bag도 준비
            if (_shuffleBag.Count == 0 || _bagCursor >= _shuffleBag.Count)
                RebuildShuffleBag();

            PlayNext(src);
        }
    }

    // =========================
    // 메인 업데이트
    // =========================

    private void Update()
    {
        // 타겟이 없어도 재생목록은 굴러가야 하므로 분리
        TickPlaylist();

        if (targets == null || targets.Count == 0) return;

        _timer += Time.unscaledDeltaTime;
        if (_timer < updateInterval) return;
        _timer = 0f;

        CacheBaseScalesIfNeeded(force: false);

        if (autoFindSources && (sources == null || sources.Count == 0))
            RefreshSources();

        float level01 = ComputeLevel01();

        // 공격/릴리즈 스무딩(알파/스케일 공통으로 사용)
        float t = updateInterval;
        float k = (level01 >= _smoothed01) ? attack : release;
        float lerp = 1f - Mathf.Exp(-t / Mathf.Max(0.0001f, k));
        _smoothed01 = Mathf.Lerp(_smoothed01, level01, lerp);

        // 1) 알파 적용
        int alphaByte = Mathf.RoundToInt(Mathf.Lerp(minAlpha, maxAlpha, _smoothed01));
        alphaByte = Mathf.Clamp(alphaByte, 0, 255);
        float a = alphaByte / 255f;

        // 2) 스케일 적용(같은 _smoothed01 사용)
        Vector3 scaleMul = Vector3.Lerp(minScaleMultiplier, maxScaleMultiplier, _smoothed01);

        for (int i = 0; i < targets.Count; i++)
        {
            var sr = targets[i];
            if (!sr) continue;

            // 알파
            var c = sr.color;
            c.a = a;
            sr.color = c;

            // 스케일
            if (enableScale)
            {
                Transform tr = sr.transform;

                Vector3 baseScale = tr.localScale;
                if (useInitialScaleAsBase && _baseScales != null && i < _baseScales.Length)
                    baseScale = _baseScales[i];

                tr.localScale = new Vector3(
                    baseScale.x * scaleMul.x,
                    baseScale.y * scaleMul.y,
                    baseScale.z * scaleMul.z
                );
            }
        }
    }

    private float ComputeLevel01()
    {
        var src = GetPrimarySource();
        if (!src || !src.isActiveAndEnabled || !src.isPlaying) return 0f;

        src.GetOutputData(_buffer, 0);

        double acc = 0.0;
        for (int s = 0; s < _buffer.Length; s++)
        {
            float v = _buffer[s];
            acc += v * v;
        }

        float rms = Mathf.Sqrt((float)(acc / _buffer.Length));
        float v01 = Mathf.Max(0f, rms - noiseGate) * sensitivity;
        return Mathf.Clamp01(v01);
    }

    // (옵션) 런타임에 재생목록을 교체하고 즉시 재생 시작하고 싶을 때 호출용
    public void SetPlaylistAndPlay(List<AudioClip> newPlaylist, bool forcePickNew = true)
    {
        clipsToSpawn = newPlaylist;
        _shuffleBag.Clear();
        _bagCursor = 0;

        if (spawnOnEnable)
            EnsureSingleSource();

        StartPlaylistIfPossible(forcePickNew);
    }
}
