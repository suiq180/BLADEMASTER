using System;
using System.Collections.Generic;
using UnityEngine;

/// 맵별 몬스터·보스 기획서 §7.0 공용 재생기: 한 번 재생하고 사라지는 픽셀 이펙트 + 풀링.
/// PixelVfx.Play("shadow/curse", pos, scale: 3f, color: 보라) — 반환된 핸들로 특정 프레임 콜백·중지 가능.
public static class PixelVfx
{
    public const string ResourcesFolder = "BM/Vfx/";
    static readonly Dictionary<string, PixelVfxClip> clips = new();
    static readonly Stack<PixelVfxPlayer> pool = new();
    static Transform poolRoot;

    /// 이펙트 이름 → Resources 파일 이름("shadow/curse@lit" → "shadow__curse@lit").
    public static string AssetName(string effectName) => effectName.Replace("/", "__");

    public static PixelVfxClip Get(string effectName)
    {
        if (string.IsNullOrEmpty(effectName)) return null;
        if (clips.TryGetValue(effectName, out var c) && c != null) return c;
        c = Resources.Load<PixelVfxClip>(ResourcesFolder + AssetName(effectName));
        if (c == null) Debug.LogWarning("[PixelVfx] 이펙트 없음: " + effectName);
        clips[effectName] = c;
        return c;
    }

    /// 재생. duration > 0이고 반복 이펙트면 그 시간 동안 반복, 아니면 한 번. flipX는 좌우 반전(방향이 있는 이펙트).
    public static PixelVfxPlayer Play(string effectName, Vector3 position, float scale = 3f, Color? color = null,
        float duration = 0f, bool flipX = false, int sortingOrder = 30, Transform follow = null)
    {
        var clip = Get(effectName);
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return null;
        var p = Rent();
        p.Begin(clip, position, scale, color ?? Color.white, duration, flipX, sortingOrder, follow);
        return p;
    }

    /// 프레임 수 × 프레임 시간(반복 없이 한 번 재생할 때 걸리는 시간).
    public static float Length(string effectName)
    {
        var c = Get(effectName);
        return c == null || c.frames == null ? 0f : c.frames.Length * c.frameTime;
    }

    static PixelVfxPlayer Rent()
    {
        while (pool.Count > 0)
        {
            var p = pool.Pop();
            if (p != null) return p;
        }
        if (poolRoot == null)
        {
            var root = new GameObject("PixelVfxPool");
            UnityEngine.Object.DontDestroyOnLoad(root);
            poolRoot = root.transform;
        }
        var go = new GameObject("PixelVfx");
        go.transform.SetParent(poolRoot, false);
        go.AddComponent<SpriteRenderer>();
        return go.AddComponent<PixelVfxPlayer>();
    }

    internal static void Return(PixelVfxPlayer p)
    {
        if (p == null) return;
        p.gameObject.SetActive(false);
        if (poolRoot != null) p.transform.SetParent(poolRoot, false);
        pool.Push(p);
    }

    /// 씬이 바뀔 때 캐시를 비움(Resources 클립은 다시 불러오면 됨).
    public static void ClearCache() => clips.Clear();
}

/// 풀에서 빌려 쓰는 재생기 하나. 직접 만들지 말고 PixelVfx.Play로.
public class PixelVfxPlayer : MonoBehaviour
{
    SpriteRenderer sr;
    PixelVfxClip clip;
    float age, duration;
    int lastFrame = -1;
    Transform follow;
    Vector3 followOffset;
    readonly List<(int frame, Action action)> frameCallbacks = new();
    Action onFinished;
    bool playing;

    public bool IsPlaying => playing;
    public SpriteRenderer Renderer => sr;

    internal void Begin(PixelVfxClip c, Vector3 pos, float scale, Color color, float dur, bool flipX, int order, Transform followTarget)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        clip = c; age = 0f; duration = dur; lastFrame = -1; playing = true;
        frameCallbacks.Clear(); onFinished = null;
        follow = followTarget;
        if (follow != null) { transform.SetParent(null, false); followOffset = pos - follow.position; }
        transform.position = pos;
        transform.localScale = new Vector3(scale, scale, 1f);
        transform.rotation = Quaternion.identity;
        sr.color = color; sr.flipX = flipX; sr.sortingOrder = order;
        sr.sprite = c.frames[0];
        gameObject.SetActive(true);
    }

    /// 지정 프레임(0부터)이 처음 보이는 순간에 호출. 판정 타이밍 맞추기용(예: 화염 기둥 5프레임부터 판정).
    public PixelVfxPlayer OnFrame(int frame, Action action) { frameCallbacks.Add((frame, action)); return this; }
    public PixelVfxPlayer OnFinished(Action action) { onFinished += action; return this; }
    public PixelVfxPlayer Rotate(float degrees) { transform.rotation = Quaternion.Euler(0f, 0f, degrees); return this; }

    public void Stop()
    {
        if (!playing) return;
        playing = false;
        var done = onFinished; onFinished = null;
        frameCallbacks.Clear();
        PixelVfx.Return(this);
        done?.Invoke();
    }

    void Update()
    {
        if (!playing || clip == null) return;
        age += Time.deltaTime;
        if (follow != null) transform.position = follow.position + followOffset;

        int n = clip.frames.Length;
        int f = Mathf.FloorToInt(age / Mathf.Max(0.01f, clip.frameTime));
        bool looping = clip.loop && duration > 0f;
        if (!looping && f >= n) { Stop(); return; }
        if (looping && age >= duration) { Stop(); return; }

        int shown = looping ? f % n : f;
        if (shown != lastFrame)
        {
            sr.sprite = clip.frames[shown];
            // 건너뛴 프레임의 콜백도 빠짐없이(프레임이 느릴 때)
            for (int i = 0; i < frameCallbacks.Count; i++)
            {
                var cb = frameCallbacks[i];
                if (cb.frame > lastFrame && cb.frame <= f) cb.action?.Invoke();
            }
            lastFrame = f;
        }
    }

    void OnDisable()
    {
        // 씬 전환으로 따라가던 대상이 사라지면 풀로 돌아감
        if (playing && follow == null && transform.parent == null) playing = false;
    }
}
