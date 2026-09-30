using System.Collections.Generic;
using UnityEngine;

/// Q/W/E/R 낙인 종류. 평타(A)는 낙인을 주고받지 않는다(무쿨 연타로 시스템이 무의미해지는 것 방지).
public enum ComboTag
{
    None,
    Rend,       // Q 교차 베기 — 열상
    Pierce,     // W 원거리 검기 — 관통
    Shock,      // E 슬래시 대시 — 충격
    Shatter,    // R 검기난무 — 파쇄
}

public enum ComboArchetype
{
    /// 대상 단일 고정 배율 추가 피해(스플래시 없음) — 보스전 특화.
    Execute,
    /// 대상 추가 피해 + 작은 반경 스플래시.
    Burst,
    /// 주변 다른 적 N마리에게 전파 피해.
    Chain,
}

public readonly struct ComboReaction
{
    public readonly string DisplayName;
    public readonly ComboArchetype Archetype;
    public readonly float DamageMultiplier;
    public readonly float Radius;
    public readonly int ChainTargets;

    public ComboReaction(string displayName, ComboArchetype archetype, float damageMultiplier,
        float radius = 0f, int chainTargets = 0)
    {
        DisplayName = displayName;
        Archetype = archetype;
        DamageMultiplier = damageMultiplier;
        Radius = radius;
        ChainTargets = chainTargets;
    }
}

/// 낙인 지속시간·조합별 반응표. 조합은 순서 무관(정렬 키로 저장).
public static class ComboTagTable
{
    public static float TagDuration(ComboTag tag) => tag switch
    {
        ComboTag.Rend => 4.5f,
        ComboTag.Pierce => 4.5f,
        ComboTag.Shock => 4.0f,
        ComboTag.Shatter => 4.0f,
        _ => 0f,
    };

    /// 낙인별 표식 색(적 스프라이트 틴트·플로팅 텍스트 공용).
    public static Color TagColor(ComboTag tag) => tag switch
    {
        ComboTag.Rend => new Color(1f, 0.35f, 0.25f),
        ComboTag.Pierce => new Color(0.25f, 0.95f, 1f),
        ComboTag.Shock => new Color(0.85f, 0.4f, 1f),
        ComboTag.Shatter => new Color(1f, 0.85f, 0.3f),
        _ => Color.white,
    };

    static readonly Dictionary<(ComboTag, ComboTag), ComboReaction> Reactions = new()
    {
        [SortedKey(ComboTag.Rend, ComboTag.Pierce)] = new ComboReaction("파열", ComboArchetype.Burst, 0.6f, radius: 1.4f),
        [SortedKey(ComboTag.Rend, ComboTag.Shock)] = new ComboReaction("연쇄베기", ComboArchetype.Execute, 0.8f),
        [SortedKey(ComboTag.Rend, ComboTag.Shatter)] = new ComboReaction("출혈폭발", ComboArchetype.Execute, 1.0f),
        [SortedKey(ComboTag.Pierce, ComboTag.Shock)] = new ComboReaction("관통충격", ComboArchetype.Burst, 0.65f, radius: 1.6f),
        [SortedKey(ComboTag.Pierce, ComboTag.Shatter)] = new ComboReaction("검기연쇄", ComboArchetype.Chain, 0.5f, radius: 2.2f, chainTargets: 2),
        [SortedKey(ComboTag.Shock, ComboTag.Shatter)] = new ComboReaction("완전붕괴", ComboArchetype.Execute, 0.9f),
    };

    public static bool TryGet(ComboTag a, ComboTag b, out ComboReaction reaction)
        => Reactions.TryGetValue(SortedKey(a, b), out reaction);

    static (ComboTag, ComboTag) SortedKey(ComboTag a, ComboTag b)
        => (int)a <= (int)b ? (a, b) : (b, a);
}
