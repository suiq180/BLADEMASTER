using UnityEngine;

// QA 점검용 헬퍼 (2026-11-12). 에디터가 백그라운드라 플레이 루프가 안 돌아서 Step으로 프레임을 넘긴다.
public static class QaHelpers
{
    public const string ShotDir = "C:/Users/suiq1/AppData/Local/Temp/claude/99498fb866642093/512d4537-a9d1-4d94-82a9-aded0c5e136f/scratchpad/";

    public static void Steps(int frames, int sleepMs = 0)
    {
        UnityEditor.EditorApplication.isPaused = true;
        for (int i = 0; i < frames; i++)
        {
            if (sleepMs > 0) System.Threading.Thread.Sleep(sleepMs);
            UnityEditor.EditorApplication.Step();
        }
    }

    public static void Shot(string name, int w = 1280, int h = 720)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(ShotDir + name, tex.EncodeToPNG());
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }
}
