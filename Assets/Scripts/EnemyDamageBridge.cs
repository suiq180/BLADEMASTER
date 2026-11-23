using UnityEngine;

/// 적에게 들어가는 모든 피해의 단일 경로(평타·스킬·투사체·출혈·콤보 반응).
/// 2026-11-04(전투밸런스 단계 1): 적 AI 7종을 <see cref="IEnemyHealth"/>로 묶고, 방어·치명 계산을
/// <see cref="DamageCalc"/> 한 곳에서 하도록 합침. 같은 오브젝트에 AI가 여러 개면 켜져 있는 쪽만 맞음
/// → 스테이지 2 Boss(꺼진 BossAI + 켜진 EnragedSkeletonBossAI)가 분노 해골로 피해를 받게 됨(B-1).
public static class EnemyDamageBridge
{
    /// 피해가 실제로 들어간 직후. 체력바·데미지 숫자·밸런스 기록이 구독한다.
    public static event System.Action<IEnemyHealth, GameObject, DamageInfo, DamageResult> EnemyDamaged;

    /// 대상 오브젝트(또는 그 부모)에서 지금 피해를 받을 AI를 찾는다. 켜진 것 우선.
    public static IEnemyHealth ResolveTarget(GameObject target)
    {
        if (target == null) return null;
        var all = target.GetComponentsInParent<IEnemyHealth>(true);
        IEnemyHealth fallback = null;
        for (int i = 0; i < all.Length; i++)
        {
            IEnemyHealth h = all[i];
            if (h is Behaviour b && b.isActiveAndEnabled) return h;
            fallback ??= h;
        }
        return fallback;
    }

    public static bool ApplyDamage(GameObject target, DamageInfo info, out DamageResult result)
    {
        result = default;
        if (target == null || info.raw <= 0) return false;

        IEnemyHealth h = ResolveTarget(target);
        if (h == null || h.IsDead) return false;

        PlayerController pc = PlayerController.Instance;
        // 치명은 타격마다·대상마다 따로 판정(관통 W가 3마리를 맞히면 3번)
        if (info.IsDirectPlayerHit && !info.isCrit && pc != null && Random.value < pc.CritChance + info.bonusCritChance)
            info.isCrit = true;

        float pen = info.source == DamageSource.Bleed || pc == null ? 0f : pc.DefensePenetration;
        result.final = DamageCalc.Compute(info, h.Defense, pen, pc != null ? pc.CritDamage : 1.5f);
        // 개구리 방패병 정면 막기 등 — 최종 피해에 한 번 곱함(최소 1)
        if ((h as Component).TryGetComponent<IIncomingDamageModifier>(out var mod))
            result.final = Mathf.Max(1, Mathf.RoundToInt(result.final * mod.IncomingDamageMultiplier(info)));
        result.isCrit = info.isCrit;
        result.wasBoss = h.IsBoss;

        h.TakeDamage(result.final);
        result.killed = h.IsDead;
        if (!result.killed)
            EnemyKnockback.Apply(h, (h as Component).gameObject, info.source);   // 보완목록 FX-1

        if (result.isCrit)
        {
            // 치명 피드백(기획서 §8.4): 이어지는 히트스탑 0.07→0.09초, 짧고 높은 효과음
            PlayerController.Instance?.MarkCritThisFrame();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCritHit();
        }

        EnemyDamaged?.Invoke(h, (h as Component).gameObject, info, result);
        return true;
    }

    // ── 기존 호출부 호환 오버로드 (raw 그대로 넣음) ──

    public static bool ApplyDamage(GameObject root, int amount)
    {
        return ApplyDamage(root, new DamageInfo(amount, DamageSource.Other), out _);
    }

    /// <summary>
    /// 데미지를 적용하고 대상이 보스였는지 wasBoss로 알려줍니다.
    /// 직접 타격(스킬·투사체) 호출부가 PlayerController.NotifyCombatHit로 히트스탑 강도를 구분할 때 사용.
    /// DOT(EnemyBleedDot)는 히트스탑이 틱마다 걸리지 않도록 여기서 NotifyCombatHit을 호출하지 않는다.
    /// </summary>
    public static bool ApplyDamage(GameObject root, int amount, out bool wasBoss)
    {
        bool applied = ApplyDamage(root, new DamageInfo(amount, DamageSource.Other), out DamageResult r);
        wasBoss = r.wasBoss;
        return applied;
    }

    /// <summary>
    /// Q/W/E/R처럼 콤보 낙인을 주고받는 스킬 전용. 피해 적용 후 낙인/반응 판정을
    /// <see cref="EnemyComboTagState"/>에 위임한다. 반응 피해는 원시피해(raw) 기준(기획서 §2.1).
    /// </summary>
    public static bool ApplyDamage(GameObject root, DamageInfo info, ComboTag tag, out bool wasBoss)
    {
        bool applied = ApplyDamage(root, info, out DamageResult r);
        wasBoss = r.wasBoss;
        if (applied && tag != ComboTag.None)
            EnemyComboTagState.OnSkillHit(root, tag, info.raw, wasBoss);
        return applied;
    }

    public static bool ApplyDamage(GameObject root, int amount, ComboTag tag, out bool wasBoss)
    {
        return ApplyDamage(root, new DamageInfo(amount, DamageSource.Other), tag, out wasBoss);
    }
}
