/// 플레이어가 때릴 수 있는 적 AI 공통 창구(일반 4종 + 보스 3종).
/// 체력 상태는 각 AI가 그대로 갖고, 피해는 반드시 <see cref="EnemyDamageBridge"/>를 거쳐 들어온다.
/// 한 오브젝트에 여러 개가 붙어 있으면(예: 스테이지 2 Boss = BossAI + EnragedSkeletonBossAI)
/// 켜져 있는 쪽만 피해를 받는다.
public interface IEnemyHealth
{
    int CurrentHealth { get; }
    int MaxHealth { get; }
    /// 방어력(기획서 §2). 단계 1에서는 모든 적 0.
    int Defense { get; }
    bool IsDead { get; }
    bool IsBoss { get; }
    /// 방어·치명이 이미 반영된 최종 피해를 받는다. 직접 부르지 말고 브리지를 쓸 것.
    void TakeDamage(int finalDamage);
    /// 최대 체력 변경(웨이브·스테이지·정예·보스 배율). refill이면 현재 체력도 최대로 채운다.
    /// 필드를 직접 바꾸면 Awake가 먼저 세팅한 현재 체력이 옛 값으로 남는다(기획서 §10 단계 1).
    void SetMaxHealth(int max, bool refill);
}
