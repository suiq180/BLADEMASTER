using UnityEngine;

/// <summary>다운로드한 프리팹만 스킬 VFX로 쓸 때 공용 스폰(정렬 순서·방향 보정).</summary>
public static class SkillImportedVfxUtil
{
    public static GameObject TrySpawn(GameObject prefab, Vector3 worldPosition, Quaternion worldRotation, float autoReleaseSeconds)
    {
        if (SkillFxTuning.SuppressAllSkillVfx || prefab == null) return null;
        return VfxPool.Spawn(prefab, worldPosition, worldRotation, autoReleaseSeconds);
    }

    public static GameObject TrySpawnWithSorting(GameObject prefab, Vector3 worldPosition, Quaternion worldRotation,
        float autoReleaseSeconds, int sortingOrder)
    {
        GameObject go = TrySpawn(prefab, worldPosition, worldRotation, autoReleaseSeconds);
        if (go == null) return null;
        ApplySortingOrder(go, sortingOrder);
        return go;
    }

    /// <summary>좌우 대칭이 필요한 슬래시류 — dirX &lt; 0 이면 Y 180°.</summary>
    public static GameObject TrySpawnFacing(GameObject prefab, Vector3 worldPosition, float dirX,
        float autoReleaseSeconds, int sortingOrder, float uniformScale = 1f)
    {
        Quaternion rot = dirX < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        GameObject go = TrySpawnWithSorting(prefab, worldPosition, rot, autoReleaseSeconds, sortingOrder);
        if (go != null && uniformScale > 0.001f)
            go.transform.localScale = Vector3.one * uniformScale;
        return go;
    }

    public static void ApplySortingOrder(GameObject root, int baseOrder)
    {
        if (root == null) return;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            r.sortingOrder = baseOrder;
    }
}
