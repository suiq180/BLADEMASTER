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

        if (root.TryGetComponent<BossAI>(out BossAI boss))
        {
            boss.TakeDamage(amount);
            wasBoss = true;
            return true;
        }

        return false;
    }
}
