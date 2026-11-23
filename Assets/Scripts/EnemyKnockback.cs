using UnityEngine;

/// 보완목록 FX-1: 플레이어 타격에 적이 짧게 밀림. <see cref="EnemyDamageBridge"/>가 피해 직후 호출.
/// AI는 피격 경직 동안 속도를 0으로 덮어쓰므로 속도가 아니라 MovePosition으로 정해진 거리만큼 민다.
/// 거리·저항은 <see cref="CombatBalanceConfig.Knockback"/>.
[DisallowMultipleComponent]
public class EnemyKnockback : MonoBehaviour
{
    Rigidbody2D rb;
    float remaining;     // 남은 밀림 거리(부호 = 방향)
    float speed;         // 초당 이동 거리

    public static void Apply(IEnemyHealth target, GameObject root, DamageSource source)
    {
        if (target == null || root == null || target.IsBoss || target.IsDead) return;
        var cfg = CombatBalanceConfig.Active.knockback;

        float distance = source switch
        {
            DamageSource.Basic => cfg.basic,
            DamageSource.Q or DamageSource.W or DamageSource.E => cfg.skill,
            DamageSource.R => cfg.rPerTick,
            _ => 0f,   // 출혈·콤보 반응·기타는 밀지 않음
        };
        if (distance <= 0f) return;

        if (root.GetComponent<EliteMarker>() != null) distance *= cfg.elite;
        if (root.GetComponent<EnemyFlyingEyeAI>() != null) distance *= cfg.flying;
        if (root.TryGetComponent<EnemyBalanceId>(out var id) && id.id == "Mushroom") distance *= cfg.mushroom;

        PlayerController pc = PlayerController.Instance;
        float dir = pc != null ? Mathf.Sign(root.transform.position.x - pc.transform.position.x) : 1f;
        if (dir == 0f) dir = 1f;

        var kb = root.GetComponent<EnemyKnockback>() ?? root.AddComponent<EnemyKnockback>();
        kb.Push(dir * distance, Mathf.Max(0.02f, cfg.duration));
    }

    void Awake() => rb = GetComponent<Rigidbody2D>();

    void Push(float signedDistance, float duration)
    {
        // 연타(R 5틱 등)는 덮어쓰지 않고 남은 거리에 더함 — 한 번에 너무 멀리 가지 않게 1유닛에서 자름
        remaining = Mathf.Clamp(remaining + signedDistance, -1f, 1f);
        speed = Mathf.Abs(signedDistance) / duration;
    }

    void FixedUpdate()
    {
        if (Mathf.Approximately(remaining, 0f)) return;
        if (rb == null || rb.bodyType == RigidbodyType2D.Static) { remaining = 0f; return; }   // 사망 처리된 적

        float step = Mathf.Min(Mathf.Abs(remaining), speed * Time.fixedDeltaTime) * Mathf.Sign(remaining);
        rb.MovePosition(rb.position + new Vector2(step, 0f));
        remaining -= step;
    }
}
