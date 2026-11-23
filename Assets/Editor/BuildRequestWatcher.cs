using System.IO;
using UnityEditor;

/// 파일로 배포 빌드를 요청하는 통로. <c>Library/BM_BuildRequest.txt</c>가 있으면 지우고 빌드를 시작한다(내용: windows / webgl / all).
/// MCP script-execute로 빌드를 부르면 그 임시 어셈블리(경로 없음) 때문에 Input System의 link.xml 생성 단계가
/// "String conversion error"로 실패해서, 스크립트 실행 없이 빌드를 걸 수 있게 만듦. 메뉴 빌드는 그대로 써도 됨.
/// (재컴파일로 도메인을 새로 띄운 직후 이 파일이 처리되므로 그 임시 어셈블리가 남아 있지 않음)
[InitializeOnLoad]
static class BuildRequestWatcher
{
    const string RequestFile = "Library/BM_BuildRequest.txt";

    static BuildRequestWatcher() => EditorApplication.update += Check;

    static void Check()
    {
        if (!File.Exists(RequestFile)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string what = File.ReadAllText(RequestFile).Trim().ToLowerInvariant();
        File.Delete(RequestFile);
        // 내용: "windows" / "webgl" / "all"
        if (what == "webgl" || what == "all") BladeMasterBuild.BuildWebGL();
        if (what == "windows" || what == "all" || what.Length == 0) BladeMasterBuild.BuildWindows();
    }
}
