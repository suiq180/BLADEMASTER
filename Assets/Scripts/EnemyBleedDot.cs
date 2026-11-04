using System.Collections;
using UnityEngine;

/// Q 베기(희귀~) 출혈: 주기 피해. 동일 적 중첩 시 틱 수가 늘어나고 틱 피해는 높은 쪽 적용.
[DisallowMultipleComponent]
public class EnemyBleedDot : MonoBehaviour
{
    Coroutine running;
    int tickDamage;
    int ticksQueued;
    float tickInterval;

    public static void TryApply(GameObject enemyRoot, int perTickDamage, int tickCount, float intervalSeconds)
    {
        if (enemyRoot == null || perTickDamage <= 0 || tickCount <= 0) return;

        EnemyBleedDot bleed = enemyRoot.GetComponent<EnemyBleedDot>();
        if (bleed == null) bleed = enemyRoot.AddComponent<EnemyBleedDot>();
        bleed.EnqueueBleed(perTickDamage, tickCount, intervalSeconds);
    }

    void EnqueueBleed(int perTick, int count, float interval)
    {
        tickDamage = Mathf.Max(tickDamage, perTick);
        ticksQueued += count;
        tickInterval = Mathf.Max(0.12f, interval);

        if (running != null) StopCoroutine(running);
        running = StartCoroutine(BleedRoutine());
    }

    IEnumerator BleedRoutine()
    {
        while (ticksQueued > 0)
        {
            // 출혈은 방어 무시·치명 없음(전투밸런스 기획서 §2.1)
            EnemyDamageBridge.ApplyDamage(gameObject, new DamageInfo(tickDamage, DamageSource.Bleed, ignoreDefense: true), out _);
            ticksQueued--;

            yield return new WaitForSeconds(tickInterval);
            if (!isActiveAndEnabled) yield break;
        }

        running = null;
        ticksQueued = 0;
        tickDamage = 0;
        Destroy(this);
    }
}
