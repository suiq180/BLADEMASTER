#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Built-in RP에서는 NamuFX 등 Shader Graph(URP) 머티리얼이 핑크로 보입니다.
/// URP 자산을 만들고 <see cref="GraphicsSettings.defaultRenderPipeline"/>에 연결합니다.
/// </summary>
public static class BladeMasterUrpRenderingSetup
{
    const string SettingsFolder = "Assets/Settings";
    const string RenderingFolder = "Assets/Settings/Rendering";
    const string RendererPath = RenderingFolder + "/BladeMaster_Renderer2D.asset";
    const string PipelinePath = RenderingFolder + "/BladeMaster_URP.asset";

    [InitializeOnLoadMethod]
    static void TryAssignExistingPipeline()
    {
        if (GraphicsSettings.defaultRenderPipeline != null)
            return;
        var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (existing != null)
            GraphicsSettings.defaultRenderPipeline = existing;
    }

    [MenuItem("BLADEMASTER/Rendering/URP 적용 (Shader Graph 핑크 수정)")]
    public static void CreateOrRefreshUrpAndAssign()
    {
        try
        {
            EnsureFolder(SettingsFolder);
            EnsureFolder(RenderingFolder);

            var r2d = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (r2d == null)
            {
                var newR2d = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(newR2d, RendererPath);
                r2d = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            }

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(r2d);
                using (var so = new SerializedObject(urp))
                {
                    var prop = so.FindProperty("m_RendererType");
                    if (prop != null)
                        prop.enumValueIndex = (int)RendererType._2DRenderer;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                AssetDatabase.CreateAsset(urp, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            EditorUtility.SetDirty(r2d);
            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BladeMaster] URP 적용됨: {PipelinePath}. 씬/게임 뷰를 확인하세요.");
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[BladeMaster] URP 설정 실패 — Package Manager에서 URP가 설치됐는지 확인한 뒤 메뉴를 다시 실행하세요.\n" + e);
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = System.IO.Path.GetFileName(path);
        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
            return;
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
