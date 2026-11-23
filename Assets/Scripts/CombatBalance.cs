using UnityEngine;

/// 전투밸런스 기획서 §2~7을 실제 수치로 바꾸는 계산 모음. 값은 전부 <see cref="CombatBalanceConfig"/>에서 읽는다.
/// 씬·프리팹에 직렬화된 옛 값(평타 22, 몹 체력 등)은 런타임에 여기 값으로 덮어쓴다(기획서 부록 A 주의사항).
public static class CombatBalance
{
    static CombatBalanceConfig Cfg => CombatBalanceConfig.Active;

    // ───────── 스킬 ─────────

    /// 등급배율(모든 스킬 공통, §4.1).
    public static float TierMultiplier(SkillTier t)
    {
        float[] table = Cfg.skills.tierMultiplier;
        int i = t switch { SkillTier.Rare => 1, SkillTier.Epic => 2, SkillTier.Legendary => 3, _ => 0 };
        return table != null && i < table.Length ? table[i] : 1f;
    }

    /// 레벨배율 = 1 + 0.08 × (Lv − 1), 모든 스킬 공통.
    public static float LevelMultiplier(int skillLevel) => 1f + Cfg.skills.levelBonusPerLevel * (Mathf.Max(1, skillLevel) - 1);

    /// 원시피해 = ATK × 계수 × 등급배율 × 레벨배율 (§2). 방어·치명은 브리지에서.
    public static int SkillRaw(float coefficient, SkillTier tier, int skillLevel)
    {
        float atk = PlayerController.Instance != null ? PlayerController.Instance.AttackPower : Cfg.player.attack;
        return Mathf.Max(1, Mathf.RoundToInt(atk * coefficient * TierMultiplier(tier) * LevelMultiplier(skillLevel)));
    }

    // ───────── 몬스터 (§6) ─────────

    public static CombatBalanceConfig.MonsterStat MonsterBase(GameObject g)
    {
        // 프리팹에 EnemyBalanceId가 있으면 그 id(같은 AI를 쓰는 버섯 괴물 등), 없으면 AI 종류로 판별
        var explicitId = g.GetComponent<EnemyBalanceId>();
        string id = explicitId != null && !string.IsNullOrEmpty(explicitId.id) ? explicitId.id
            : g.GetComponent<EnemyFlyingEyeAI>() != null ? "FlyingEye"
            : g.GetComponent<EnemyDashAI>() != null ? "Goblin"
            : g.GetComponent<EnemyRangedAI>() != null ? "Ranged"
            : g.GetComponent<EnemyAI>() != null ? "Skeleton"
            : null;   // 보스 등 일반 몹이 아니면 손대지 않음
        if (id == null) return null;
        foreach (var m in Cfg.monsters)
            if (m.id == id) return m;
        return null;
    }

    public static float WaveHealthMult(int wave) => 1f + Cfg.scaling.healthPerWave * (Mathf.Max(1, wave) - 1);
    public static float WaveAttackMult(int wave) => 1f + Cfg.scaling.attackPerWave * (Mathf.Max(1, wave) - 1);
    /// §7.2: 몹 체력이 웨이브마다 오르는 만큼 XP도 올림(중반 레벨업 늘어짐 해결).
    public static float WaveXpMult(int wave) => 1f + Cfg.scaling.xpPerWave * (Mathf.Max(1, wave) - 1);

    static T StageValue<T>(T[] arr, int stage, T fallback) =>
        arr != null && arr.Length > 0 ? arr[Mathf.Clamp(stage - 1, 0, arr.Length - 1)] : fallback;

    public static float StageHealthMult(int stage) => StageValue(Cfg.scaling.stageHealth, stage, 1f);
    public static float StageAttackMult(int stage) => StageValue(Cfg.scaling.stageAttack, stage, 1f);
    public static int StageDefense(int stage) => StageValue(Cfg.scaling.stageDefense, stage, 0);
    public static float StageXpMult(int stage) => StageValue(Cfg.scaling.stageXp, stage, 1f);

    /// 현재 런의 스테이지 번호(1~3).
    public static int CurrentStage => Mathf.Clamp(RunSessionState.SelectedCampaignStageIndex + 1, 1, 3);

    /// 스폰된 일반 몹에 기본값 × 웨이브·스테이지 배율 × 웨이브 성향 × 정예를 적용(§6.3).
    /// 정예는 한 번만: 정예 복제본(EliteMarker 있음)이면 그 규칙만, 아니면 런타임 정예 판정(rolledElite)만.
    public static void ApplyToSpawnedEnemy(GameObject g, int wave, int stage,
        float flavorHealth, float flavorAttack, bool rolledElite)
    {
        var baseStat = MonsterBase(g);
        if (baseStat == null) return;

        var marker = g.GetComponent<EliteMarker>();
        bool isElite = marker != null || rolledElite;
        if (rolledElite && marker == null)
        {
            marker = g.AddComponent<EliteMarker>();
            marker.kind = EliteMarker.Kind.Elite;
        }
        CombatBalanceConfig.EliteRule rule = !isElite ? null
            : marker.kind == EliteMarker.Kind.Crimson ? Cfg.crimson : Cfg.elite;
        if (isElite) EliteAura.Attach(g, marker.kind);   // 보완목록 FX-3: 발밑 오라

        float hp = baseStat.health * WaveHealthMult(wave) * StageHealthMult(stage) * flavorHealth * (rule != null ? rule.healthMult : 1f);
        float atk = baseStat.attack * WaveAttackMult(wave) * StageAttackMult(stage) * flavorAttack * (rule != null ? rule.attackMult : 1f);
        int def = baseStat.defense + StageDefense(stage) + (rule != null ? rule.defenseAdd : 0);
        int xp = rule != null && rule.fixedXp > 0 ? rule.fixedXp
            : Mathf.RoundToInt(baseStat.xp * WaveXpMult(wave) * StageXpMult(stage) * (rule != null ? rule.xpMult : 1f));

        int hpI = Mathf.Max(1, Mathf.RoundToInt(hp));
        int atkI = Mathf.Max(1, Mathf.RoundToInt(atk));

        // 체력은 SetMaxHealth로(Awake가 먼저 세팅한 현재 체력까지 채움 — 단계 1 버그)
        if (g.TryGetComponent<EnemyAI>(out var a)) { a.SetMaxHealth(hpI, true); a.attackDamage = atkI; a.defense = def; a.xpReward = xp; }
        if (g.TryGetComponent<EnemyDashAI>(out var d)) { d.SetMaxHealth(hpI, true); d.contactDamage = atkI; d.defense = def; d.xpReward = xp; }
        if (g.TryGetComponent<EnemyRangedAI>(out var r)) { r.SetMaxHealth(hpI, true); r.projectileDamage = atkI; r.defense = def; r.xpReward = xp; }
        if (g.TryGetComponent<EnemyFlyingEyeAI>(out var f)) { f.SetMaxHealth(hpI, true); f.projectileDamage = atkI; f.defense = def; f.xpReward = xp; }
    }

    // ───────── 보스 (§6.4) ─────────

    public static CombatBalanceConfig.BossStat BossForStage(int stage)
    {
        var bosses = Cfg.bosses;
        return bosses != null && bosses.Length > 0 ? bosses[Mathf.Clamp(stage - 1, 0, bosses.Length - 1)] : null;
    }

    public static void ApplyToBoss(BossAI b, int stage)
    {
        var s = BossForStage(stage); if (b == null || s == null) return;
        b.SetMaxHealth(s.health, true); b.attack1Damage = s.attackA; b.attack2Damage = s.attackB; b.defense = s.defense; b.xpReward = s.xp;
    }

    public static void ApplyToBoss(EnragedSkeletonBossAI b, int stage)
    {
        var s = BossForStage(stage); if (b == null || s == null) return;
        b.SetMaxHealth(s.health, true); b.attack1Damage = s.attackA; b.attack2Damage = s.attackB; b.defense = s.defense; b.xpReward = s.xp;
    }

    /// 맵 보스(강령술사·그림자 마법사·대악마): 체력·방어·XP만. 패턴 피해는 기획서 §7 표 값을 각 AI가 가짐.
    public static void ApplyToBoss(MapBossBase b, int stage)
    {
        var s = BossForStage(stage); if (b == null || s == null) return;
        b.SetMaxHealth(s.health, true); b.defense = s.defense; b.xpReward = s.xp;
        b.damageMul = StageAttackMult(stage);
    }

    public static void ApplyToBoss(BringerOfDeathBossAI b, int stage)
    {
        var s = BossForStage(stage); if (b == null || s == null) return;
        // 원래 비율 유지: 마법탄은 광역의 2/3 정도(17/24 → 30이면 21)
        b.spellBoltDamage = Mathf.Max(1, Mathf.RoundToInt(s.attackB * (b.castAoeDamage > 0 ? b.spellBoltDamage / (float)b.castAoeDamage : 0.7f)));
        b.SetMaxHealth(s.health, true); b.meleeDamage = s.attackA; b.castAoeDamage = s.attackB; b.defense = s.defense; b.xpReward = s.xp;
    }
}
