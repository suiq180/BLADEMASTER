using UnityEngine;
using UnityEngine.Serialization;

/// 웨이브 보너스로 해금·강화되는 스킬 상태. Q/W/E/R 네 스킬만 사용합니다.
public class PlayerSkillUnlocks : MonoBehaviour
{
    [Header("Q 교차 베기")]
    [InspectorName("Q 해금")]
    public bool crossSlashUnlocked;
    [Min(0)]
    [InspectorName("Q 레벨")]
    public int crossSlashSkillLevel;
    [InspectorName("Q 등급")]
    public SkillTier crossSlashTier = SkillTier.Common;

    [Header("W 원거리 검기")]
    [InspectorName("W 해금")]
    public bool bladeBoltUnlocked;
    [Min(0)]
    [InspectorName("W 레벨")]
    public int bladeBoltSkillLevel;
    [InspectorName("W 등급")]
    public SkillTier bladeBoltTier = SkillTier.Rare;

    [Header("E 슬래시 대시")]
    [InspectorName("E 해금")]
    public bool slashDashUnlocked;
    [Min(0)]
    [InspectorName("E 레벨")]
    public int slashDashSkillLevel;
    [InspectorName("E 등급")]
    public SkillTier slashDashTier = SkillTier.Rare;

    [Header("R 검기난무")]
    [FormerlySerializedAs("dualGHUnlocked")]
    [InspectorName("R 해금")]
    public bool bladeStormUnlocked;
    [FormerlySerializedAs("dualGHSkillLevel")]
    [Min(0)]
    [InspectorName("R 레벨")]
    public int bladeStormSkillLevel;
    [FormerlySerializedAs("dualTierG")]
    [InspectorName("R 등급")]
    public SkillTier bladeStormTier = SkillTier.Legendary;

    PlayerSlashDashSkill slashCache;

    void Awake()
    {
        slashCache = GetComponent<PlayerSlashDashSkill>();
    }

    void OnEnable()
    {
        if (bladeStormUnlocked && bladeStormSkillLevel < 1) bladeStormSkillLevel = 1;
        if (slashDashUnlocked && slashDashSkillLevel < 1) slashDashSkillLevel = 1;
        if (bladeBoltUnlocked && bladeBoltSkillLevel < 1) bladeBoltSkillLevel = 1;
        if (crossSlashUnlocked && crossSlashSkillLevel < 1) crossSlashSkillLevel = 1;
        slashCache ??= GetComponent<PlayerSlashDashSkill>();
        if (slashCache != null && slashDashUnlocked)
            slashCache.ApplyProgressionFromUnlocks();
    }

    public void UnlockOrUpgradeBladeBolt() => UnlockOrUpgradeBladeBolt(SkillTier.Rare);

    public void UnlockOrUpgradeBladeBolt(SkillTier offeredTier)
    {
        if (!bladeBoltUnlocked)
        {
            bladeBoltUnlocked = true;
            bladeBoltSkillLevel = Mathf.Max(1, bladeBoltSkillLevel);
            bladeBoltTier = SkillTierUtil.MaxTier(SkillTier.Rare, offeredTier);
        }
        else
        {
            bladeBoltSkillLevel = Mathf.Max(1, bladeBoltSkillLevel + 1);
            if (SkillTierUtil.TierRank(offeredTier) > SkillTierUtil.TierRank(bladeBoltTier))
                bladeBoltTier = offeredTier;
        }
    }

    public void UnlockSlashDash() => UnlockOrUpgradeSlashDash(SkillTier.Rare);

    public void UnlockOrUpgradeSlashDash(SkillTier offeredTier)
    {
        if (!slashDashUnlocked)
        {
            slashDashUnlocked = true;
            slashDashSkillLevel = Mathf.Max(1, slashDashSkillLevel);
            slashDashTier = offeredTier;
        }
        else
        {
            slashDashSkillLevel = Mathf.Max(1, slashDashSkillLevel + 1);
            if (SkillTierUtil.TierRank(offeredTier) > SkillTierUtil.TierRank(slashDashTier))
                slashDashTier = offeredTier;
        }

        slashCache ??= GetComponent<PlayerSlashDashSkill>();
        if (slashCache != null)
            slashCache.ApplyProgressionFromUnlocks();
    }

    public void UnlockOrUpgradeBladeStorm(SkillTier offeredTier)
    {
        if (!bladeStormUnlocked)
        {
            bladeStormUnlocked = true;
            bladeStormSkillLevel = Mathf.Max(1, bladeStormSkillLevel);
            bladeStormTier = SkillTierUtil.MaxTier(SkillTier.Legendary, offeredTier);
        }
        else
        {
            bladeStormSkillLevel = Mathf.Max(1, bladeStormSkillLevel + 1);
            if (SkillTierUtil.TierRank(offeredTier) > SkillTierUtil.TierRank(bladeStormTier))
                bladeStormTier = offeredTier;
        }
    }

    /// <summary>웨이브 보너스 호환: 예전 DualGH 이름.</summary>
    public void UnlockOrUpgradeDualGH(SkillTier offeredTier) => UnlockOrUpgradeBladeStorm(offeredTier);

    public void UnlockOrUpgradeCrossSlash(SkillTier offeredTier)
    {
        if (!crossSlashUnlocked)
        {
            crossSlashUnlocked = true;
            crossSlashSkillLevel = Mathf.Max(1, crossSlashSkillLevel);
            crossSlashTier = offeredTier;
        }
        else
        {
            crossSlashSkillLevel = Mathf.Max(1, crossSlashSkillLevel + 1);
            if (SkillTierUtil.TierRank(offeredTier) > SkillTierUtil.TierRank(crossSlashTier))
                crossSlashTier = offeredTier;
        }
    }
}
