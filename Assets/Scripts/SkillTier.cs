using UnityEngine;

/// 웨이브 보상 등급(스킬 강화 등). UI 색·밸런스 스케일에 사용.
/// 순서 강도: Common < Rare < Narrative < Epic < Legendary (enum 숫자와 무관할 수 있음 → <see cref="SkillTierUtil.TierRank"/>)
public enum SkillTier
{
    [InspectorName("일반")]
    Common = 0,
    [InspectorName("고급")]
    Rare = 1,
    [InspectorName("에픽")]
    Epic = 2,
    [InspectorName("전설")]
    Legendary = 3,
    /// <summary>서사(청색) — Y/H 기본 등급.</summary>
    [InspectorName("서사")]
    Narrative = 4
}

public static class SkillTierUtil
{
    public static readonly Color CommonColor = new Color(0.72f, 0.72f, 0.74f, 1f);
    public static readonly Color RareColor = new Color(0.28f, 0.82f, 0.38f, 1f);
    public static readonly Color NarrativeColor = new Color(0.32f, 0.62f, 1f, 1f);
    public static readonly Color EpicColor = new Color(0.72f, 0.42f, 1f, 1f);
    public static readonly Color LegendaryColor = new Color(1f, 0.86f, 0.22f, 1f);

    /// <summary>등급 강도 0~4 (비교·밸런스용).</summary>
    public static int TierRank(SkillTier t) =>
        t switch
        {
            SkillTier.Common => 0,
            SkillTier.Rare => 1,
            SkillTier.Narrative => 2,
            SkillTier.Epic => 3,
            SkillTier.Legendary => 4,
            _ => 0
        };

    public static SkillTier MaxTier(SkillTier a, SkillTier b) =>
        TierRank(a) >= TierRank(b) ? a : b;

    public static bool TierAtLeast(SkillTier t, SkillTier threshold) =>
        TierRank(t) >= TierRank(threshold);

    public static Color GetColor(SkillTier t)
    {
        return t switch
        {
            SkillTier.Rare => RareColor,
            SkillTier.Narrative => NarrativeColor,
            SkillTier.Epic => EpicColor,
            SkillTier.Legendary => LegendaryColor,
            _ => CommonColor,
        };
    }

    /// <summary>등급별 추가 이펙트 스폰 횟수(고급부터 1+, 전설은 3).</summary>
    public static int BonusVfxSpawns(SkillTier t)
    {
        return TierRank(t) switch
        {
            0 => 0,
            1 => 1,
            2 => 1,
            3 => 2,
            _ => 3
        };
    }

    /// <summary>시전 전 짧은 준비 시간(초). 높을수록 길게.</summary>
    public static float CastWindupSeconds(SkillTier t) => 0.02f + 0.045f * TierRank(t);

    /// <summary>데미지 배율(레벨 보정 전).</summary>
    public static float GlobalDamageMultiplier(SkillTier t) =>
        t switch
        {
            SkillTier.Common => 1f,
            SkillTier.Rare => 1.1f,
            SkillTier.Narrative => 1.16f,
            SkillTier.Epic => 1.24f,
            SkillTier.Legendary => 1.34f,
            _ => 1f
        };

    /// <summary>방금 클리어한 웨이브 번호 기준 전설 단일 추첨 확률(테이블 9).</summary>
    public static float LegendaryChanceForWaveCleared(int clearedWaveNumber)
    {
        if (clearedWaveNumber <= 4) return 0.01f;
        if (clearedWaveNumber <= 9) return 0.03f;
        if (clearedWaveNumber <= 14) return 0.07f;
        return 0.12f;
    }

    /// <summary>전설 확률 L, 서사 소량, 나머지 에픽·고급·일반.</summary>
    public static SkillTier RollTier(int clearedWaveNumber)
    {
        float L = LegendaryChanceForWaveCleared(clearedWaveNumber);
        float remainder = Mathf.Clamp01(1f - L);
        float pNarrative = remainder * 0.08f;
        float pEpic = remainder * 0.12f;
        float pRare = remainder * 0.28f;
        float pCommon = remainder * 0.52f;

        float r = Random.value;
        if (r < L) return SkillTier.Legendary;
        r -= L;
        if (r < pNarrative) return SkillTier.Narrative;
        r -= pNarrative;
        if (r < pEpic) return SkillTier.Epic;
        r -= pEpic;
        if (r < pRare) return SkillTier.Rare;
        r -= pRare;
        if (r < pCommon) return SkillTier.Common;
        return SkillTier.Common;
    }

    public static string ShortKo(SkillTier t)
    {
        return t switch
        {
            SkillTier.Common => "일반",
            SkillTier.Rare => "고급",
            SkillTier.Narrative => "서사",
            SkillTier.Epic => "에픽",
            SkillTier.Legendary => "전설",
            _ => "일반",
        };
    }
}
