using UnityEngine;

/// 해상도·화면 모드 설정(보완목록 BD-2). PlayerPrefs에 저장하고 게임 시작 때 한 번 적용.
/// 기본값은 모니터 해상도 + 전체 창(BD-1, ProjectSettings와 같음). 에디터에서는 적용하지 않음.
public static class DisplaySettings
{
    const string PrefResolution = "BM_ResolutionIndex";
    const string PrefWindowed = "BM_Windowed";

    /// 0 = 모니터 기본, 나머지는 고정 16:9 해상도
    static readonly Vector2Int[] Resolutions =
    {
        Vector2Int.zero,
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
    };

    public static int ResolutionIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(PrefResolution, 0), 0, Resolutions.Length - 1);
        private set { PlayerPrefs.SetInt(PrefResolution, value); PlayerPrefs.Save(); }
    }

    public static bool Windowed
    {
        get => PlayerPrefs.GetInt(PrefWindowed, 0) != 0;
        private set { PlayerPrefs.SetInt(PrefWindowed, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static string ResolutionLabel
    {
        get
        {
            Vector2Int r = Resolutions[ResolutionIndex];
            return r == Vector2Int.zero ? "모니터 기본" : $"{r.x}×{r.y}";
        }
    }

    public static string ModeLabel => Windowed ? "창모드" : "전체 창";

    public static void CycleResolution()
    {
        ResolutionIndex = (ResolutionIndex + 1) % Resolutions.Length;
        Apply();
    }

    public static void ToggleWindowed()
    {
        Windowed = !Windowed;
        Apply();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyOnStartup()
    {
        // 저장된 값이 없으면 ProjectSettings 기본(모니터 해상도·전체 창)을 그대로 씀
        if (!PlayerPrefs.HasKey(PrefResolution) && !PlayerPrefs.HasKey(PrefWindowed)) return;
        Apply();
    }

    static void Apply()
    {
        if (Application.isEditor) return;

        Vector2Int r = Resolutions[ResolutionIndex];
        Resolution monitor = Screen.currentResolution;
        int w = r == Vector2Int.zero ? monitor.width : r.x;
        int h = r == Vector2Int.zero ? monitor.height : r.y;
        FullScreenMode mode = Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        Screen.SetResolution(w, h, mode);
    }
}
