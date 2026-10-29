using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Q/W/E/R 스킬 밸런스. <see cref="PlayerController"/>가 apply 시 각 컴포넌트에 덮어씁니다.
/// </summary>
[Serializable]
public class PlayerSkillBalanceSheet
{
    [Serializable]
    public class CrossSlashRow
    {
        [Tooltip("Q 교차 베기 기본 데미지(등급·레벨 배율 전)")]
        [InspectorName("기본 데미지")]
        public int baseDamage = 15;
        [InspectorName("전방 판정 거리")]
        public float forwardReach = 2.4f;
        [InspectorName("십자 가로 반폭")]
        public float crossHalfWidth = 0.38f;
        [InspectorName("십자 세로 반높이")]
        public float verticalHalfHeight = 1.25f;
        [Range(1, 2)]
        [InspectorName("피해 판정 축 개수")]
        public int damageAxisCount = 2;
        [InspectorName("재사용 대기(초)")]
        public float cooldown = 7f;
        [InspectorName("스태미나 소모")]
        public float staminaCost = 24f;
    }

    [Serializable]
    public class BladeBoltRow
    {
        [InspectorName("데미지")]
        public int damage = 22;
        [InspectorName("명중 반경")]
        public float boltHitRadius = 1.36f;
        [InspectorName("비행 속도")]
        public float boltSpeed = 16f;
        [InspectorName("최대 비행 시간(초)")]
        public float boltLifetime = 1.45f;
        [InspectorName("최대 비행 거리")]
        public float boltMaxRange = 20f;
        [InspectorName("재사용 대기(초)")]
        public float cooldown = 5.25f;
        [InspectorName("스태미나 소모")]
        public float staminaCost = 28f;
    }

    [Serializable]
    public class SlashDashRow
    {
        [InspectorName("데미지")]
        public int damage = 26;
        [InspectorName("스윕 반경")]
        public float sweepRadius = 1.32f;
        [InspectorName("전방 중심 오프셋")]
        public float sweepForwardOffset = 0.48f;
        [InspectorName("슬라이드 지속(초)")]
        public float slideDuration = 0.155f;
        [InspectorName("슬라이드 속도")]
        public float slideSpeed = 30f;
        [Min(1)]
        [InspectorName("피해 판정 주기(N프레임)")]
        public int sweepDamageEveryNFixedFrames = 1;
        [InspectorName("재사용 대기(초)")]
        public float cooldown = 6.5f;
        [InspectorName("스태미나 소모")]
        public float staminaCost = 42f;
    }

    [Serializable]
    public class BladeStormRow
    {
        [InspectorName("R 검기난무 데미지")]
        public int damage = 30;
        [InspectorName("R 검기난무 반경")]
        public float range = 2.4f;
        [InspectorName("R 재사용 대기(초)")]
        public float cooldown = 3.2f;
        [Range(1, 12)]
        [Tooltip("타격 횟수(사운드 슬라이스와 동일 권장)")]
        [InspectorName("타격 횟수")]
        public int stormHitTicks = 5;
    }

    [InspectorName("Q — 교차 베기")]
    public CrossSlashRow crossSlash = new CrossSlashRow();
    [InspectorName("W — 원거리 검기")]
    public BladeBoltRow bladeBolt = new BladeBoltRow();
    [InspectorName("E — 슬래시 대시")]
    public SlashDashRow slashDash = new SlashDashRow();
    [FormerlySerializedAs("dualGh")]
    [InspectorName("R — 검기난무")]
    public BladeStormRow bladeStorm = new BladeStormRow();
}
