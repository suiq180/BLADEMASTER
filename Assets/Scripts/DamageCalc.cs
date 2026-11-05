using UnityEngine;

/// 전투밸런스 기획서 §2 공식. 모든 직접 타격·출혈·반응 피해가 여기서 최종값이 된다.
///   유효DEF    = DEF × (1 − 방어관통)
///   방어감소율 = 유효DEF / (유효DEF + DefenseConstant)
///   최종피해   = raw × (치명 ? 치명피해 : 1) × (1 − 방어감소율) × 편차 → 반올림, 최소 1
/// 2026-11-04 단계 1: 경로만 하나로 합침. DEF 0·편차 0·치명은 호출부가 정할 때만이라 기존 수치와 동일.
/// 단계 3: 방어 상수·편차는 <see cref="CombatBalanceConfig"/>에서 읽음.
public static class DamageCalc
{
    static float DefenseConstant => Mathf.Max(1f, CombatBalanceConfig.Active.formula.defenseConstant);

    /// 측정용 런타임 스위치(F6 DPS 측정기). 켜면 설정과 무관하게 편차 0. 에셋은 건드리지 않음.
    public static bool ForceNoVariance;

    /// 피해 편차(±). 설정의 varianceEnabled가 꺼져 있거나 측정 중이면 0.
    static float Variance
    {
        get
        {
            var f = CombatBalanceConfig.Active.formula;
            return f.varianceEnabled && !ForceNoVariance ? Mathf.Max(0f, f.variance) : 0f;
        }
    }

    /// <param name="critMultiplier">치명 피해 배율(플레이어 치명 피해 스탯, 기본 1.5)</param>
    public static int Compute(DamageInfo info, int defense, float defensePenetration = 0f, float critMultiplier = 1.5f)
    {
        float dmg = Mathf.Max(0, info.raw);
        if (info.isCrit)
            dmg *= Mathf.Max(1f, critMultiplier);

        if (!info.ignoreDefense && defense > 0)
        {
            float effDef = defense * (1f - Mathf.Clamp01(defensePenetration));
            dmg *= 1f - effDef / (effDef + DefenseConstant);
        }

        if (Variance > 0f)
            dmg *= Random.Range(1f - Variance, 1f + Variance);

        return Mathf.Max(1, Mathf.RoundToInt(dmg));
    }
}
