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

    // 반응 이펙트(콤보반응_이펙트_기획 2026-11-24 §3). 이름은 PixelVfx 이펙트 이름(Resources/BM/Vfx).
    /// 메인 이펙트. Burst는 판정 반경에 맞춰 크기 계산, Chain은 대상 → 맞은 적 선(가로로 늘림).
    public readonly string MainVfx;
    /// 보조 이펙트(없으면 null). Burst = 바닥 링(반경에 맞춤), Chain = 맞은 적마다 적중 이펙트.
    public readonly string SubVfx;
    /// 이펙트 틴트 = 반응 이름 글자색(두 낙인 색을 섞은 색).
    public readonly Color Tint;
    /// 메인 이펙트 배율(Burst는 반경으로 계산하므로 무시).
    public readonly float VfxScale;

    public ComboReaction(string displayName, ComboArchetype archetype, float damageMultiplier,
        float radius = 0f, int chainTargets = 0,
        string mainVfx = null, string subVfx = null, Color? tint = null, float vfxScale = 2.5f)
    {
        DisplayName = displayName;
        Archetype = archetype;
        DamageMultiplier = damageMultiplier;
        Radius = radius;
        ChainTargets = chainTargets;
        MainVfx = mainVfx;
        SubVfx = subVfx;
        Tint = tint ?? Color.white;
        VfxScale = vfxScale;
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
        // 재질: 열상 = 피·베기, 관통 = 빛·검기, 충격 = 번개, 파쇄 = 파편. 이펙트는 모두 PVFX Foundry(CC0).
        [SortedKey(ComboTag.Rend, ComboTag.Pierce)] = new ComboReaction("파열", ComboArchetype.Burst, 0.6f, radius: 1.4f,
            mainVfx: "explosions/arcane-burst", subVfx: "impacts/shockwave-ring", tint: Hex(0xFF8FA8)),
        [SortedKey(ComboTag.Rend, ComboTag.Shock)] = new ComboReaction("연쇄베기", ComboArchetype.Execute, 0.8f,
            mainVfx: "melee/sword-combo", subVfx: "impacts/hit-spark", tint: Hex(0xE05AD8), vfxScale: 2.5f),
        [SortedKey(ComboTag.Rend, ComboTag.Shatter)] = new ComboReaction("출혈폭발", ComboArchetype.Execute, 1.0f,
            mainVfx: "impacts/blood-splat", subVfx: "impacts/crit-hit", tint: Hex(0xFF3B30), vfxScale: 1.8f),   // 2.5는 옆 적까지 덮어 대상 키 정도로
        [SortedKey(ComboTag.Pierce, ComboTag.Shock)] = new ComboReaction("관통충격", ComboArchetype.Burst, 0.65f, radius: 1.6f,
            mainVfx: "lightning/static-burst", tint: Hex(0x8FA8FF)),
        [SortedKey(ComboTag.Pierce, ComboTag.Shatter)] = new ComboReaction("검기연쇄", ComboArchetype.Chain, 0.5f, radius: 2.2f, chainTargets: 2,
            mainVfx: "lightning/chain-lightning", subVfx: "impacts/magic-hit", tint: Hex(0xD8F070), vfxScale: 2.0f),
        [SortedKey(ComboTag.Shock, ComboTag.Shatter)] = new ComboReaction("완전붕괴", ComboArchetype.Execute, 0.9f,
            mainVfx: "arcane/shield-shatter", subVfx: "impacts/rock-shatter", tint: Hex(0xFFB347), vfxScale: 3.0f),
    };

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

    public static bool TryGet(ComboTag a, ComboTag b, out ComboReaction reaction)
        => Reactions.TryGetValue(SortedKey(a, b), out reaction);

    static (ComboTag, ComboTag) SortedKey(ComboTag a, ComboTag b)
        => (int)a <= (int)b ? (a, b) : (b, a);
}
