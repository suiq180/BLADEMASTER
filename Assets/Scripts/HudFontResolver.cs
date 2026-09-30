using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// HUD용 TMP 폰트 한 곳에서 생성·캐시. Nanum TTF 실패·null 반환 시 OS 한글 폰트·TMP 기본으로 폴백합니다.
/// </summary>
public static class HudFontResolver
{
    static TMP_FontAsset s_cached;
    static Font s_cachedLegacy;

    static readonly string[] KoreanOsFontNames =
    {
        "Malgun Gothic",
        "NanumGothic",
        "Nanum Gothic",
        "Apple SD Gothic Neo",
        "Gulim",
        "Malgun Gothic Semilight",
    };

    /// <summary>레거시 UnityEngine.UI.Text용 한글 폰트(2026-09-30). TMP를 안 쓰는 런타임 UI(게임오버·토스트 등)에서
    /// "LegacyRuntime.ttf"(한글 글리프 없음)를 쓰면 한글이 □□□로 깨지는 문제 방지.</summary>
    public static Font GetLegacyFont()
    {
        if (s_cachedLegacy != null)
            return s_cachedLegacy;

        foreach (string n in KoreanOsFontNames)
        {
            try
            {
                Font os = Font.CreateDynamicFontFromOSFont(n, 42);
                if (os != null)
                {
                    s_cachedLegacy = os;
                    return s_cachedLegacy;
                }
            }
            catch
            {
                // try next
            }
        }

        s_cachedLegacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return s_cachedLegacy;
    }

    public static TMP_FontAsset GetFont()
    {
        if (s_cached != null)
            return s_cached;

        s_cached = TryCreateFromStreamingNanum();
        if (s_cached != null)
        {
            AttachFallbackChain(s_cached);
            return s_cached;
        }

        s_cached = TryCreateFromOsKoreanFonts();
        if (s_cached != null)
        {
            AttachFallbackChain(s_cached);
            return s_cached;
        }

        s_cached = TMP_Settings.defaultFontAsset;
        AttachFallbackChain(s_cached);
        return s_cached;
    }

    static TMP_FontAsset TryCreateFromStreamingNanum()
    {
        try
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Fonts", "NanumGothic-Regular.ttf");
            if (!File.Exists(path))
                return null;

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(path, 0, 42, 4, GlyphRenderMode.SDFAA, 2048, 2048);
            if (fa == null)
                Debug.LogWarning("[HudFont] NanumGothic TTF는 있으나 TMP_FontAsset 생성에 실패했습니다.");
            return fa;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[HudFont] Nanum 스트리밍 로드 예외: " + ex.Message);
            return null;
        }
    }

    static TMP_FontAsset TryCreateFromOsKoreanFonts()
    {
        string[] names =
        {
            "Malgun Gothic",
            "NanumGothic",
            "Nanum Gothic",
            "Apple SD Gothic Neo",
            "Gulim",
            "Malgun Gothic Semilight",
        };

        foreach (string n in names)
        {
            try
            {
                Font os = Font.CreateDynamicFontFromOSFont(n, 28);
                if (os == null)
                    continue;

                TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(os, 42, 4, GlyphRenderMode.SDFAA, 2048, 2048);
                if (fa != null)
                    return fa;
            }
            catch
            {
                // try next
            }
        }

        return null;
    }

    static void AttachFallbackChain(TMP_FontAsset primary)
    {
        if (primary == null)
            return;

        if (primary.fallbackFontAssetTable != null && primary.fallbackFontAssetTable.Count > 0)
            return;

        var def = TMP_Settings.defaultFontAsset;
        if (def == null)
            return;

        var list = new List<TMP_FontAsset>();
        if (def.fallbackFontAssetTable != null)
        {
            foreach (var f in def.fallbackFontAssetTable)
            {
                if (f != null && f != primary)
                    list.Add(f);
            }
        }

        if (!list.Contains(def))
            list.Insert(0, def);

        primary.fallbackFontAssetTable = list;
    }
}
