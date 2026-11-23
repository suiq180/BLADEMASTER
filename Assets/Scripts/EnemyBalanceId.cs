using UnityEngine;

/// 몬스터가 <see cref="CombatBalanceConfig.monsters"/>의 어느 항목 수치를 쓸지 지정(예: "Mushroom").
/// 없으면 AI 종류로 판별한다(EnemyDashAI = Goblin 등). 같은 AI를 쓰는 다른 몹(버섯 괴물)을 구분할 때 프리팹에 붙인다.
public class EnemyBalanceId : MonoBehaviour
{
    [Tooltip("CombatBalanceConfig.monsters의 id (Skeleton / FlyingEye / Goblin / Ranged / Mushroom / FrogGrunt / FrogGuardian / FrogPotion)")]
    public string id = "Mushroom";
}
