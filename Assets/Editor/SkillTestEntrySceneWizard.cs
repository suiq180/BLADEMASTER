#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>스킬만 빠르게 시험하기 위한 진입 씬을 생성합니다.</summary>
public static class SkillTestEntrySceneWizard
{
    const string ScenePath = "Assets/Scenes/SkillTestEntry.unity";

    [MenuItem("BLADEMASTER/Scenes/Create or Open SkillTestEntry %#&t")]
    public static void CreateOrOpen()
    {
        if (!File.Exists(ScenePath))
            BuildSceneAsset();

        EditorSceneManager.SaveOpenScenes();

        Scene sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SkillTestFromBootstrap fb = UnityEngine.Object.FindAnyObjectByType<SkillTestFromBootstrap>();
        if (fb != null) Selection.activeGameObject = fb.gameObject;
        EditorSceneManager.MarkSceneDirty(sc);
        Debug.Log($"[SkillTestEntry] 오픈됨. Play 버튼 → 자동으로 GameScene 샌드박스 로드.");
    }

    static void BuildSceneAsset()
    {
        string dir = Path.GetDirectoryName(ScenePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(Path.Combine(Application.dataPath, dir.Replace("Assets/", "")));

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        Scene scene = EditorSceneManager.GetActiveScene();

        var boot = new GameObject("SkillTestEntry");
        boot.AddComponent<SkillTestFromBootstrap>();

        EditorSceneManager.SaveScene(scene, ScenePath);

        AddToBuildSettingsIfMissing(ScenePath);

        AssetDatabase.Refresh();
    }

    static void AddToBuildSettingsIfMissing(string scenePath)
    {
        string projectRelative = scenePath.Replace("\\", "/");
        var scenes = EditorBuildSettings.scenes.ToList();

        bool has = scenes.Any(s => s.path.Replace("\\", "/") == projectRelative);
        if (!has)
        {
            scenes.Add(new EditorBuildSettingsScene(projectRelative, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[SkillTestEntry] 빌드 설정에 추가: {scenePath}");
        }
    }
}
#endif
