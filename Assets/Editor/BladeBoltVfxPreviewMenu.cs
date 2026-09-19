#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>씬에 검기 VFX 미리보기용 오브젝트를 한 번에 둡니다.</summary>
public static class BladeBoltVfxPreviewMenu
{
    [MenuItem("BLADEMASTER/VFX/Add Blade Bolt VFX Preview", false, 10)]
    public static void AddPreviewSpawner()
    {
        var go = new GameObject("BladeBolt_VfxPreview");
        go.AddComponent<BladeBoltVfxPreview>();
        Undo.RegisterCreatedObjectUndo(go, "Add Blade Bolt VFX Preview");
        Selection.activeGameObject = go;
        Debug.Log("[BladeBoltVfxPreview] 생성됨. Play 누른 뒤 스페이스 또는 자동 재생으로 확인하세요.");
    }
}
#endif
