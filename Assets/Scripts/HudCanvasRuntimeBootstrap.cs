using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;



/// 기존 씬 Canvas를 제거하고 런타임 HUD 전용 Canvas를 자동으로 구성합니다.

public static class HudCanvasRuntimeBootstrap

{

    const string LegacyCanvasName = "Canvas";

    const string RuntimeCanvasName = "GameHudCanvasRuntime";



    // 2026-10-07 버그수정: AfterSceneLoad는 프로세스당 딱 한 번만 호출된다(GameSceneRunBootstrap과
    // 동일한 한계). 타이틀→스테이지선택→게임씬 순서로 플레이하면 타이틀 로드 때 한 번 불리고 끝나서
    // GameScene 진입 시 레거시 Canvas 제거·새 HUD 생성이 전혀 안 됐음 — 플레이어가 옛날 프로토타입
    // UI(Attack=z 등)를 계속 보게 되는 원인. SceneManager.sceneLoaded 구독으로 매 씬 로드마다 재실행.

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]

    static void Hook()

    {

        SceneManager.sceneLoaded += (scene, mode) => EnsureRuntimeHudCanvas();

        EnsureRuntimeHudCanvas();

    }



    /// <summary>

    /// 레거시 Canvas 제거 후 <see cref="GameHudRoot"/>가 없으면 생성합니다.

    /// SkillTestEntry에서 즉시 LoadScene 하면 AfterSceneLoad 타이밍만으로는 HUD가 빠질 수 있어

    /// <see cref="SkillTestSession"/>의 sceneLoaded에서도 호출합니다.

    /// </summary>

    public static void EnsureRuntimeHudCanvas()

    {

        string sceneName = SceneManager.GetActiveScene().name;

        if (!SceneWantsRuntimeHud(sceneName))

        {

            DestroyRuntimeHudIfPresent();

            return;

        }



        GameObject legacy = GameObject.Find(LegacyCanvasName);

        if (legacy != null)

            Object.Destroy(legacy);



        if (Object.FindAnyObjectByType<GameHudRoot>() != null)

            return;



        var canvasGo = new GameObject(RuntimeCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),

            typeof(GraphicRaycaster), typeof(GameHudRoot));



        Canvas canvas = canvasGo.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 50;



        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920f, 1080f);

        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;



        RectTransform rt = canvasGo.GetComponent<RectTransform>();

        rt.anchorMin = Vector2.zero;

        rt.anchorMax = Vector2.one;

        rt.offsetMin = Vector2.zero;

        rt.offsetMax = Vector2.zero;

        rt.localScale = Vector3.one;

    }



    public static bool SceneWantsRuntimeHud(string sceneName)

    {

        return sceneName == "GameScene";

    }



    static void DestroyRuntimeHudIfPresent()

    {

        var hud = Object.FindAnyObjectByType<GameHudRoot>();

        if (hud != null)

            Object.Destroy(hud.gameObject);

    }

}

