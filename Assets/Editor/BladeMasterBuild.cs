using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// 배포 빌드 메뉴 (보완목록 BD-8·BD-9).
/// - 개발용 Unity MCP를 빼고 빌드: UNITY_MCP_EXCLUDE_FROM_COMPILATION을 이 빌드에만 정의한다.
///   MCP 패키지의 모든 어셈블리와 Assets/Plugins/NuGet DLL(define 제약)이 이 심볼이 있으면 빠진다. 에디터는 영향 없음.
/// - 빌드 후 BurstDebugInformation_DoNotShip 폴더를 지우고, Managed 폴더에 MCP DLL이 남았는지 검사한다.
public static class BladeMasterBuild
{
    const string ExcludeMcpDefine = "UNITY_MCP_EXCLUDE_FROM_COMPILATION";
    const string OutputDir = "Builds/Windows";

    [MenuItem("BLADEMASTER/배포 빌드 (Windows)")]
    public static void BuildWindows()
    {
        string exe = Path.Combine(OutputDir, PlayerSettings.productName + ".exe");
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
            extraScriptingDefines = new[] { ExcludeMcpDefine },
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"[BladeMasterBuild] 빌드 실패: {report.summary.result}, 에러 {report.summary.totalErrors}개");
            return;
        }

        foreach (string dir in Directory.GetDirectories(OutputDir, "*_BurstDebugInformation_DoNotShip"))
            Directory.Delete(dir, true);

        string managed = Path.Combine(OutputDir, PlayerSettings.productName + "_Data", "Managed");
        string[] leaked = Directory.Exists(managed)
            ? Directory.GetFiles(managed, "*.dll").Select(Path.GetFileName)
                .Where(n => n.Contains("IvanMurzak") || n.StartsWith("McpPlugin") || n.StartsWith("ReflectorNet")
                            || n.StartsWith("Microsoft.AspNetCore") || n.StartsWith("Microsoft.CodeAnalysis"))
                .ToArray()
            : new string[0];

        long sizeMb = (long)(report.summary.totalSize / (1024 * 1024));
        if (leaked.Length > 0)
            Debug.LogWarning($"[BladeMasterBuild] 빌드 성공({sizeMb}MB)이지만 MCP 관련 DLL이 남음: {string.Join(", ", leaked)}");
        else
            Debug.Log($"[BladeMasterBuild] 빌드 성공({sizeMb}MB, {report.summary.totalTime.TotalSeconds:0}초) → {Path.GetFullPath(exe)} · MCP DLL 없음");
    }

    const string WebGLOutputDir = "Builds/WebGL";

    /// 웹(itch.io 등) 빌드. Gzip + 압축 해제 폴백(서버 설정 없이도 열림), 캔버스 1280×720.
    /// 빌드 동안 플랫폼을 WebGL로 바꿨다가 끝나면 원래 플랫폼으로 되돌림(에디터 작업은 Windows 기준이라).
    [MenuItem("BLADEMASTER/배포 빌드 (WebGL)")]
    public static void BuildWebGL()
    {
        BuildTarget previous = EditorUserBuildSettings.activeBuildTarget;
        BuildTargetGroup previousGroup = BuildPipeline.GetBuildTargetGroup(previous);

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = WebGLOutputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
            extraScriptingDefines = new[] { ExcludeMcpDefine },
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        long sizeMb = (long)(report.summary.totalSize / (1024 * 1024));
        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log($"[BladeMasterBuild] WebGL 빌드 성공({sizeMb}MB, {report.summary.totalTime.TotalSeconds:0}초) → {Path.GetFullPath(WebGLOutputDir)}");
        else
            Debug.LogError($"[BladeMasterBuild] WebGL 빌드 실패: {report.summary.result}, 에러 {report.summary.totalErrors}개");

        if (EditorUserBuildSettings.activeBuildTarget != previous)
            EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previous);
    }
}
