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

        // 2026-10-07 버그수정: WebGL에서는 Font.CreateDynamicFontFromOSFont가 항상 null(브라우저에
        // OS 폰트 열람 권한이 없음) — 프로젝트 에셋으로 정식 임포트해둔 나눔고딕을 최우선으로 사용.
        Font imported = Resources.Load<Font>("Fonts/NanumGothic-Regular");
        if (imported != null)
        {
            s_cachedLegacy = imported;
            return s_cachedLegacy;
        }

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

        // 2026-10-07 버그수정: WebGL 빌드에서 한글이 □□□로 깨지던 근본 원인 — 아래 두 폴백은
        // 각각 StreamingAssets 동기 파일 읽기, OS 폰트 열람인데 둘 다 WebGL에서 동작하지 않음(브라우저
        // 샌드박스 제약). 에디터에서 미리 구워둔 정적 TMP_FontAsset(Assets/Resources/Fonts/BM_Korean_SDF,
        // 실제 사용 중인 한글 584자 전부 포함)을 최우선으로 써서 런타임 파일 I/O 자체를 없앰 — 텍스처
        // 샘플링만 하므로 플랫폼 무관하게 동일하게 동작. 새 한글 문자열을 추가했는데 □로 나오면
        // 에디터 메뉴 "BLADEMASTER/한글 보충 폰트 다시 굽기"(KoreanFontExtBaker) → 빠진 글자만
        // BM_Korean_SDF_Ext로 구워 대체 폰트로 붙음(2026-11-11, 기본 폰트는 GUID 보존을 위해 그대로 둠).
        TMP_FontAsset baked = Resources.Load<TMP_FontAsset>("Fonts/BM_Korean_SDF");
        if (baked != null)
        {
            s_cached = baked;
            AttachFallbackChain(s_cached);
            return s_cached;
        }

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
        // 2026-10-07 버그수정(코드 리뷰): GetLegacyFont()와 똑같은 목록을 따로 들고 있었음 — 하나로 합침.
        foreach (string n in KoreanOsFontNames)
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

        // 보충 폰트(BM_Korean_SDF_Ext — 기본 584자 밖의 글자, 에디터 메뉴 "BLADEMASTER/한글 보충 폰트 다시 굽기")를 맨 앞에
        TMP_FontAsset ext = Resources.Load<TMP_FontAsset>("Fonts/BM_Korean_SDF_Ext");
        if (ext != null && ext != primary)
        {
            primary.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            if (!primary.fallbackFontAssetTable.Contains(ext))
                primary.fallbackFontAssetTable.Insert(0, ext);
        }

        if (primary.fallbackFontAssetTable != null && primary.fallbackFontAssetTable.Exists(f => f != null && f != ext))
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
        if (ext != null && ext != primary)
            list.Insert(0, ext);

        primary.fallbackFontAssetTable = list;
    }
}
