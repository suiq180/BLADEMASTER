using UnityEngine;

/// 전투 피드백(머리 위 체력바·보스 체력바·데미지 숫자)을 담는 상주 오브젝트. 프리팹·씬 수정 없이 런타임 생성.
/// 셋 다 <see cref="EnemyDamageBridge.EnemyDamaged"/> 이벤트를 받아 동작한다(전투밸런스 기획서 §8).
public class CombatFeedbackHost : MonoBehaviour
{
    static CombatFeedbackHost instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("[CombatFeedback]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CombatFeedbackHost>();
        go.AddComponent<EnemyHealthBars>();
        go.AddComponent<DamageNumbers>();
        go.AddComponent<BossHealthBarHud>();
        go.AddComponent<BalanceRunLog>();
        go.AddComponent<WaveAnnouncer>();   // 웨이브 배너·보스 등장 연출(보완목록 ST-3·ST-4)
    }

    /// 대상 머리 위(콜라이더 상단) 월드 좌표. 콜라이더가 없으면 스프라이트, 그것도 없으면 위치.
    public static Vector3 TopOf(Component target, float extra)
    {
        if (target.TryGetComponent<Collider2D>(out var col) && col.enabled)
            return new Vector3(col.bounds.center.x, col.bounds.max.y + extra, 0f);
        if (target.TryGetComponent<SpriteRenderer>(out var sr) && sr.sprite != null)
            return new Vector3(sr.bounds.center.x, sr.bounds.max.y + extra, 0f);
        return target.transform.position + Vector3.up * (1f + extra);
    }
}
