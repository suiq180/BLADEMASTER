using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// 한글 보충 폰트 굽기. 기본 폰트 BM_Korean_SDF(정적 아틀라스, 584자)에 없는 글자를 찾아
/// BM_Korean_SDF_Ext(정적)로 굽고 BM_Korean_SDF의 대체 폰트 맨 앞에 붙인다.
/// 기본 폰트는 씬에서 GUID로 참조될 수 있어 지우고 다시 만들지 않는다.
/// 새 문구가 □로 나오면 메뉴 "BLADEMASTER/한글 보충 폰트 다시 굽기"만 누르면 된다(WebGL·빌드 모두 정적 아틀라스라 안전).
public static class KoreanFontExtBaker
{
    const string MainPath = "Assets/Resources/Fonts/BM_Korean_SDF.asset";
    const string ExtPath = "Assets/Resources/Fonts/BM_Korean_SDF_Ext.asset";
    const string SourceFontPath = "Assets/Resources/Fonts/NanumGothic-Regular.ttf";

    static readonly string[] ScanFolders = { "Assets/Scripts", "Assets/Resources", "Assets/Scenes" };
    static readonly string[] ScanExtensions = { ".cs", ".txt", ".unity", ".prefab" };

    [MenuItem("BLADEMASTER/한글 보충 폰트 다시 굽기")]
    public static void Bake()
    {
        var main = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MainPath);
        var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
        if (main == null || source == null)
        {
            Debug.LogError($"[KoreanFontExt] 기본 폰트({MainPath}) 또는 원본 TTF({SourceFontPath})를 찾지 못함");
            return;
        }

        string missing = CollectMissing(main);
        if (missing.Length == 0)
        {
            Debug.Log("[KoreanFontExt] 빠진 글자 없음 — 그대로 둠");
            return;
        }

        // 기본 폰트와 같은 설정(크기 60, 여백 5, SDFAA)으로 구워야 대체 글자의 굵기·크기가 같게 보임
        var ext = TMP_FontAsset.CreateFontAsset(source, Mathf.RoundToInt(main.faceInfo.pointSize), main.atlasPadding,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        ext.TryAddCharacters(missing, out string failed);
        ext.atlasPopulationMode = AtlasPopulationMode.Static;   // 런타임에 글리프를 새로 만들지 않게 잠금
        ext.name = Path.GetFileNameWithoutExtension(ExtPath);

        // 기존 보충 폰트가 있으면 같은 경로에 덮어씀(대체 폰트 연결은 아래에서 다시 함)
        var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ExtPath);
        if (old != null)
        {
            main.fallbackFontAssetTable?.Remove(old);
            AssetDatabase.DeleteAsset(ExtPath);
        }

        AssetDatabase.CreateAsset(ext, ExtPath);
        ext.atlasTexture.name = ext.name + " Atlas";
        AssetDatabase.AddObjectToAsset(ext.atlasTexture, ext);
        ext.material.name = ext.name + " Material";
        AssetDatabase.AddObjectToAsset(ext.material, ext);

        main.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
        main.fallbackFontAssetTable.RemoveAll(f => f == null);
        main.fallbackFontAssetTable.Insert(0, ext);
        EditorUtility.SetDirty(main);
        EditorUtility.SetDirty(ext);
        AssetDatabase.SaveAssets();

        Debug.Log($"[KoreanFontExt] 보충 폰트에 {missing.Length - failed.Length}자 구움: {missing}" +
                  (failed.Length > 0 ? $" / 원본 폰트에 없는 글자: {failed}" : ""));
    }

    /// 스크립트·텍스트·씬에서 쓰는 한글·기호 중 기본 폰트에 없는 글자.
    static string CollectMissing(TMP_FontAsset main)
    {
        var chars = new HashSet<char>();
        var escape = new Regex(@"\\u([0-9a-fA-F]{4})");   // 씬 YAML은 한글을 \uXXXX로 저장
        foreach (string folder in ScanFolders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (string file in Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                if (!ScanExtensions.Contains(Path.GetExtension(file).ToLowerInvariant())) continue;
                string text = File.ReadAllText(file, Encoding.UTF8);
                foreach (Match m in escape.Matches(text))
                    chars.Add((char)System.Convert.ToInt32(m.Groups[1].Value, 16));
                foreach (char c in text)
                    chars.Add(c);
            }
        }

        var sb = new StringBuilder();
        foreach (char c in chars.OrderBy(c => c))
        {
            bool wanted = (c >= 0xAC00 && c <= 0xD7A3)    // 한글 음절
                          || (c >= 0x3130 && c <= 0x318F) // 한글 자모
                          || (c >= 0x2000 && c <= 0x2BFF) // 문장부호·화살표·도형(—, ·, →, ★ 등)
                          || c == 0x00D7 || c == 0x00B7;  // ×, ·
            if (wanted && !main.HasCharacter(c, false, false))
                sb.Append(c);
        }
        return sb.ToString();
    }
}
