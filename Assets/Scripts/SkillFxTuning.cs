using UnityEngine;

/// <summary>
/// 프로토타입 스킬 VFX 볼륨·지속·부가 배율 단일 진입점.
/// 플레이 느낌만 바꿀 때는 숫자를 이 클래스에서만 조정하면 됩니다.
/// </summary>
public static class SkillFxTuning
{
    /// <summary>켜면 스킬 프리팹·검기 투사체·검기난무 등 스킬 VFX를 생략합니다. Q(교차)는 에셋스토어 프리팹(<see cref="PlayerCrossSlashSkill"/>)이라 이 플래그와 무관합니다. 기본은 꺼져 있음(일반 플레이에서 이펙트 표시).</summary>
    public static bool SuppressAllSkillVfx = false;

    /// <summary>레거시 스케일 상수(일부 튜닝 문서·향후 확장용).</summary>
    public const float ArcSpawnScaleMul = 1.62f;

    public const float WideSlashScaleMul = 1.48f;

    public const float CrescentProjectileScaleMul = 1.52f;

    /// <summary>브레이드 아크 지속(가독성·체감 볼륨).</summary>
    public const float ArcDurationMul = 1.28f;

    public const float ArcFadeExpandMul = 1.42f;

    /// <summary>검기(W) 직진 슬래시 스프라이트 추가 배율 — 가로 긴 전용 PNG에 맞춤.</summary>
    public const float BoltTravelSpriteMul = 1.28f;

    /// <summary>스파클 입자 스케일 하한·상한 배율.</summary>
    public const float SparkletScaleMul = 1.35f;
}
