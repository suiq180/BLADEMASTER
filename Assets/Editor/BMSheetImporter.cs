#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// 외부 스프라이트 시트(개구리 부족·보스·PVFX)를 프로젝트로 가져오는 공용 도구.
/// 맵별 몬스터·보스 기획서 §8.1 임포트 규칙: Multiple, 프레임 크기대로 슬라이스, Filter Point, Compression None.
/// 피벗은 캐릭터 발밑(투명 영역을 뺀 실제 그림 기준)으로 잡는다.
public static class BMSheetImporter
{
    /// 시트의 모든 프레임을 합친 불투명 영역(픽셀, 프레임 왼쪽 아래 기준). 없으면 frame 전체.
    public static RectInt OpaqueBounds(string srcAbsPath, int frameW, int frameH, int maxFrames = int.MaxValue)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(srcAbsPath));
        int cols = Mathf.Max(1, tex.width / frameW), rows = Mathf.Max(1, tex.height / frameH);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        Color32[] px = tex.GetPixels32();
        int n = 0;
        for (int r = 0; r < rows && n < maxFrames; r++)
        for (int c = 0; c < cols && n < maxFrames; c++, n++)
        {
            int ox = c * frameW, oy = tex.height - (r + 1) * frameH;
            for (int y = 0; y < frameH; y++)
            for (int x = 0; x < frameW; x++)
            {
                if (px[(oy + y) * tex.width + ox + x].a <= 10) continue;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
        }
        Object.DestroyImmediate(tex);
        return maxX < 0 ? new RectInt(0, 0, frameW, frameH) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    /// 시트를 dstAssetPath로 복사하고 프레임 단위로 자른다(왼쪽→오른쪽, 위→아래). pivotPx는 프레임 왼쪽 아래 기준 픽셀.
    /// skipEmpty면 완전히 투명한 칸은 건너뜀(마지막 줄이 덜 찬 그리드 시트).
    public static Sprite[] ImportSheet(string srcAbsPath, string dstAssetPath, int frameW, int frameH, Vector2 pivotPx,
        float ppu = 100f, int maxFrames = int.MaxValue, bool skipEmpty = false)
    {
        string dir = Path.GetDirectoryName(dstAssetPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.Copy(srcAbsPath, dstAssetPath, true);
        AssetDatabase.ImportAsset(dstAssetPath, ImportAssetOptions.ForceSynchronousImport);

        var probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        probe.LoadImage(File.ReadAllBytes(srcAbsPath));
        int w = probe.width, h = probe.height;
        Color32[] px = skipEmpty ? probe.GetPixels32() : null;
        Object.DestroyImmediate(probe);

        var ti = (TextureImporter)AssetImporter.GetAtPath(dstAssetPath);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.spritePixelsPerUnit = ppu;
        ti.maxTextureSize = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.Max(w, h)), 32, 16384);

        string baseName = Path.GetFileNameWithoutExtension(dstAssetPath);
        int cols = w / frameW, rows = h / frameH, idx = 0;
        var metas = new List<SpriteMetaData>();
        for (int r = 0; r < rows && idx < maxFrames; r++)
        for (int c = 0; c < cols && idx < maxFrames; c++)
        {
            var rect = new Rect(c * frameW, h - (r + 1) * frameH, frameW, frameH);
            if (skipEmpty && IsEmpty(px, w, rect)) continue;
            metas.Add(new SpriteMetaData
            {
                name = baseName + "_" + idx,
                rect = rect,
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(pivotPx.x / frameW, pivotPx.y / frameH),
            });
            idx++;
        }
#pragma warning disable CS0618 // spritesheet는 Unity 6에서도 동작(2D Sprite 패키지 없이 쓸 수 있는 유일한 경로)
        ti.spritesheet = metas.ToArray();
#pragma warning restore CS0618
        ti.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(dstAssetPath).OfType<Sprite>()
            .OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out int i) ? i : 0)
            .ToArray();
    }

    static bool IsEmpty(Color32[] px, int texW, Rect r)
    {
        for (int y = (int)r.y; y < r.yMax; y++)
        for (int x = (int)r.x; x < r.xMax; x++)
            if (px[y * texW + x].a > 10) return false;
        return true;
    }

    /// 스프라이트 프레임으로 애니메이션 클립을 만든다(이미 있으면 내용만 바꿔 GUID 유지).
    /// events: (프레임 번호, 함수 이름) — 해당 프레임이 시작되는 시점에 호출.
    public static AnimationClip MakeClip(string clipPath, Sprite[] frames, float fps, bool loop,
        params (int frame, string function)[] events)
    {
        var clip = new AnimationClip { frameRate = fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        // 마지막 프레임을 한 칸 길이만큼 유지(없으면 마지막 프레임이 0초로 끝남)
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (events != null && events.Length > 0)
            AnimationUtility.SetAnimationEvents(clip, events
                .Select(e => new AnimationEvent { time = Mathf.Min(e.frame, frames.Length) / fps, functionName = e.function })
                .ToArray());

        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(clip, existing);
            Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        string dir = Path.GetDirectoryName(clipPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }
}
#endif
