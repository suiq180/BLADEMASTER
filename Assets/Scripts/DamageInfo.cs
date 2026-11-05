using UnityEngine;

/// 피해를 준 공격 종류. 데미지 숫자 색·밸런스 기록·규칙 분기(출혈은 방어 무시 등)에 사용.
public enum DamageSource
{
    Other = 0,
    Basic,      // 평타
    Q,          // 교차 베기
    W,          // 원거리 검기
    E,          // 슬래시 대시
    R,          // 검기난무
    Bleed,      // 출혈 틱
    Reaction    // 콤보 반응
}

/// 적에게 들어가는 피해 1건. raw는 방어 적용 전 값(전투밸런스 기획서 §2의 "원시피해").
public struct DamageInfo
{
    public int raw;
    public bool isCrit;
    public DamageSource source;
    public bool ignoreDefense;
    /// 이 타격에만 더해지는 치명 확률(예: E 전설 +12%). 플레이어 치명 확률에 더해 판정.
    public float bonusCritChance;

    public DamageInfo(int raw, DamageSource source, bool isCrit = false, bool ignoreDefense = false)
    {
        this.raw = raw;
        this.source = source;
        this.isCrit = isCrit;
        this.ignoreDefense = ignoreDefense;
        bonusCritChance = 0f;
    }

    /// 플레이어가 직접 때린 타격(치명 판정 대상). 출혈·콤보 반응은 치명 없음(§2.1).
    public bool IsDirectPlayerHit =>
        source == DamageSource.Basic || source == DamageSource.Q || source == DamageSource.W ||
        source == DamageSource.E || source == DamageSource.R;
}

/// <see cref="EnemyDamageBridge"/>가 피해를 적용한 결과.
public struct DamageResult
{
    public int final;
    public bool isCrit;
    public bool wasBoss;
    public bool killed;
}
