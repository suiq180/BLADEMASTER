using UnityEngine;

/// 정예 표시(체력바 테두리 색 등). 정예 복제본(CampaignSpawnTemplates)·런타임 정예 판정(MonsterSpawner)에서 붙인다.
public class EliteMarker : MonoBehaviour
{
    public enum Kind { Elite, Crimson }
    public Kind kind = Kind.Elite;
}
