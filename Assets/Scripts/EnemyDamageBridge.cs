using UnityEngine;

/// 적 루트에 대며 TakeDamage 라우팅 (DOT·충격파 등 공용).
public static class EnemyDamageBridge
{
    public static bool ApplyDamage(GameObject root, int amount)
    {
        return ApplyDamage(root, amount, out _);
    }

    /// <summary>
    /// 데미지를 적용하고 대상이 보스(BossAI/BringerOfDeathBossAI)였는지 wasBoss로 알려줍니다.
    /// 직접 타격(스킬·투사체) 호출부가 PlayerController.NotifyCombatHit로 히트스탑/카메라 셰이크
    /// 강도를 구분해 재생할 때 사용 (2026-08-14 추가). DOT(EnemyBleedDot)는 기존 2-인자 오버로드를
    /// 그대로 사용해 틱마다 히트스탑이 걸리지 않도록 함 — 절대 여기서 NotifyCombatHit을 호출하지 말 것.
    /// </summary>
    public static bool ApplyDamage(GameObject root, int amount, out bool wasBoss)
    {
        wasBoss = false;
        if (root == null || amount <= 0) return false;

        if (root.TryGetComponent<EnemyAI>(out EnemyAI enemy))
        {
            enemy.TakeDamage(amount);
            return true;
        }

        if (root.TryGetComponent<EnemyDashAI>(out EnemyDashAI dashEnemy))
        {
            dashEnemy.TakeDamage(amount);
            return true;
        }

        if (root.TryGetComponent<EnemyRangedAI>(out EnemyRangedAI rangedEnemy))
        {
            rangedEnemy.TakeDamage(amount);
            return true;
        }

        if (root.TryGetComponent<EnemyFlyingEyeAI>(out EnemyFlyingEyeAI flying))
        {
            flying.TakeDamage(amount);
            return true;
        }

        if (root.TryGetComponent<BringerOfDeathBossAI>(out BringerOfDeathBossAI bringer))
        {
            bringer.TakeDamage(amount);
            wasBoss = true;
            return true;
        }

        // 2026-10-28 버그수정: 어둠의 삼림 보스는 같은 오브젝트에 BossAI(꺼짐)와 EnragedSkeletonBossAI(켜짐)가 함께 붙어 있다.
        // 예전엔 꺼진 BossAI가 데미지를 받아 대신 죽어서 분노·소환이 실제 전투에서 한 번도 발동하지 않았다.
        if (root.TryGetComponent<EnragedSkeletonBossAI>(out EnragedSkeletonBossAI enragedBoss) && enragedBoss.enabled)
        {
            enragedBoss.TakeDamage(amount);
            wasBoss = true;
            return true;
        }

        if (root.TryGetComponent<BossAI>(out BossAI boss))
        {
            boss.TakeDamage(amount);
            wasBoss = true;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Q/W/E/R처럼 콤보 낙인을 주고받는 스킬 전용 오버로드. 데미지 적용 후 낙인 적용/반응 판정을
    /// <see cref="EnemyComboTagState"/>에 위임한다. DOT 등 기존 호출부(2·3인자 오버로드)는 영향 없음.
    /// </summary>
    public static bool ApplyDamage(GameObject root, int amount, ComboTag tag, out bool wasBoss)
    {
        bool applied = ApplyDamage(root, amount, out wasBoss);
        if (applied && tag != ComboTag.None)
            EnemyComboTagState.OnSkillHit(root, tag, amount, wasBoss);
        return applied;
    }
}
