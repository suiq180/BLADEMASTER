#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// 보스 이펙트 임포트(맵별 몬스터·보스 기획서 §7.0 "쓰는 이펙트 목록"만, 100종 전부 넣지 않음).
/// PVFX Foundry(CC0, 1.2.0): effects/family/effect/tier/grid/sprite-sheet.png + manifest.json(8열 그리드, 프레임 시간·피벗).
/// 결과: Assets/Art/VFX/PVFX/... 시트 + Resources/BM/Vfx/<family>__<effect>[@lit].asset(PixelVfxClip).
public static class BossVfxImport
{
    const string PvfxSrc = "../../_다운로드에셋/extracted/PVFX-Foundry-1.2.0/";
    const string LuciferSrc = "../../_다운로드에셋/extracted/Foozle_2DE0002_Lucifer_Effects_Pixel_Art/Foozle_2DE0002_Lucifer_Effects_Pixel_Art/";
    const string ArtDst = "Assets/Art/VFX/";
    const string ClipDst = "Assets/Resources/BM/Vfx/";

    static readonly string[] Strict =
    {
        "shadow/curse", "shadow/void-implosion", "arcane/rune-trap", "impacts/shockwave-ring", "shadow/soul-drain",
        "melee/shadow-claw", "shadow/shadow-tendrils", "shadow/shadow-bolt", "arcane/blink-out", "arcane/teleport-in",
        "impacts/ground-slam", "fire/ground-flames", "fire/fire-pillar", "fire/fireball-impact", "fire/meteor-strike",
        "arcane/magic-circle", "smoke/dash-dust", "status/burning-aura", "explosions/fire-nova", "explosions/big-explosion",
        "fire/lava-burst", "explosions/implosion", "impacts/hit-spark", "impacts/crit-hit",
        "projectiles/fireball-flight",   // 2026-11-24 대악마 화염구 탄막(저스트회피 기획서 §4.3)
        // 2026-11-24 콤보 반응 이펙트(콤보반응_이펙트_기획 §3)
        "explosions/arcane-burst", "melee/sword-combo", "impacts/blood-splat", "lightning/static-burst",
        "lightning/chain-lightning", "impacts/magic-hit", "arcane/shield-shatter", "impacts/rock-shatter",
    };
    // 큰 연출(등장·분노·사망)은 빛 번짐 있는 lit
    static readonly string[] Lit = { "shadow/void-implosion", "explosions/fire-nova", "explosions/big-explosion", "fire/lava-burst", "explosions/implosion" };

    [System.Serializable] class Duration { public int numerator_ms = 70; public int denominator = 1; }
    [System.Serializable] class Frame { public Duration duration; }
    [System.Serializable] class Manifest { public string loop_mode; public int[] source_size; public int[] pivot; public Frame[] frames; }

    static string Abs(string rel) => Path.GetFullPath(Path.Combine(Application.dataPath, rel));

    [MenuItem("BLADEMASTER/에셋 임포트/보스 이펙트 (PVFX·Lucifer)")]
    public static void ImportAll()
    {
        foreach (var n in Strict) ImportPvfx(n, "strict");
        foreach (var n in Lit) ImportPvfx(n, "lit");
        ImportLuciferWaves();
        string lic = Abs(PvfxSrc + "LICENSE.txt");
        if (File.Exists(lic)) { Directory.CreateDirectory(ArtDst + "PVFX"); File.Copy(lic, ArtDst + "PVFX/LICENSE.txt", true); }
        string notice = Abs(PvfxSrc + "THIRD_PARTY_NOTICES.txt");
        if (File.Exists(notice)) File.Copy(notice, ArtDst + "PVFX/THIRD_PARTY_NOTICES.txt", true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BossVfxImport] 이펙트 임포트 완료");
    }

    static void ImportPvfx(string effect, string tier)
    {
        string dir = Abs(PvfxSrc + "effects/" + effect + "/" + tier + "/grid/");
        var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(dir + "manifest.json"));
        int w = m.source_size[0], h = m.source_size[1];
        // manifest 피벗은 프레임 왼쪽 위 기준 → Unity는 왼쪽 아래 기준
        var pivot = new Vector2(m.pivot[0], h - m.pivot[1]);
        string dst = ArtDst + "PVFX/" + effect + "/" + tier + ".png";
        var sprites = BMSheetImporter.ImportSheet(dir + "sprite-sheet.png", dst, w, h, pivot, 100f, m.frames.Length);

        var d = m.frames[0].duration;
        float frameTime = d.numerator_ms / 1000f / Mathf.Max(1, d.denominator);
        string name = tier == "lit" ? effect + "@lit" : effect;
        SaveClip(name, sprites, frameTime, m.loop_mode == "loop");
    }

    /// Lucifer 파동(대악마 분노 충격파). 가로 한 줄 시트, 프레임은 정사각(높이 = 프레임 폭).
    static void ImportLuciferWaves()
    {
        foreach (var dirName in new[] { "Left", "Right" })
        {
            string src = Abs(LuciferSrc + "Effects/Wave/Big/" + dirName + "/WaveBig" + dirName + ".png");
            if (!File.Exists(src)) { Debug.LogWarning("[BossVfxImport] 없음: " + src); continue; }
            var probe = new Texture2D(2, 2); probe.LoadImage(File.ReadAllBytes(src));
            int fh = probe.height, fw = probe.height, n = probe.width / fw;
            Object.DestroyImmediate(probe);
            var b = BMSheetImporter.OpaqueBounds(src, fw, fh, n);
            var sprites = BMSheetImporter.ImportSheet(src, ArtDst + "Lucifer/WaveBig" + dirName + ".png", fw, fh,
                new Vector2(b.center.x, b.yMin), 100f, n);
            SaveClip("lucifer/wave-big-" + dirName.ToLower(), sprites, 0.08f, true);
        }
    }

    public static void SaveClip(string effectName, Sprite[] frames, float frameTime, bool loop)
    {
        Directory.CreateDirectory(ClipDst);
        string path = ClipDst + PixelVfx.AssetName(effectName) + ".asset";
        var clip = AssetDatabase.LoadAssetAtPath<PixelVfxClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = ScriptableObject.CreateInstance<PixelVfxClip>();
        clip.effectName = effectName;
        clip.frames = frames;
        clip.frameTime = frameTime;
        clip.loop = loop;
        if (isNew) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);
    }
}
#endif
