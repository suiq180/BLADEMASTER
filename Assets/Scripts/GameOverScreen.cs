using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬에 GameOverManager/패널이 없어도 동작하는 런타임 게임오버 오버레이.
/// PlayerController.Die()에서 참조가 비어 있을 때 폴백으로 호출한다.
/// 클릭 또는 아무 키 입력 시 타이틀 씬으로 복귀한다.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    const string TitleSceneName = "TitleScene";

    static GameOverScreen instance;

    float armedAtUnscaled;
    float cachedTimeScale = 1f;

    public static void Show()
    {
        if (instance != null)
            return;

        var root = new GameObject("GameOverScreen (Runtime)");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameOverScreen>();
        instance.Build(root);
    }

    void Build(GameObject root)
    {
        armedAtUnscaled = Time.unscaledTime;
        cachedTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        var canvasGo = new GameObject("Canvas");
        canvasGo.transform.SetParent(root.transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var bg = NewChild(canvasGo.transform, "Dim");
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.82f);
        Stretch(bg);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var title = NewChild(canvasGo.transform, "Title");
        var titleText = title.gameObject.AddComponent<Text>();
        titleText.font = font;
        titleText.text = "GAME OVER";
        titleText.fontSize = 96;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(0.92f, 0.16f, 0.16f, 1f);
        Stretch(title);
        title.anchoredPosition = new Vector2(0f, 60f);

        var hint = NewChild(canvasGo.transform, "Hint");
        var hintText = hint.gameObject.AddComponent<Text>();
        hintText.font = font;
        hintText.text = "클릭 또는 아무 키를 누르면 타이틀로 돌아갑니다";
        hintText.fontSize = 36;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        Stretch(hint);
        hint.anchoredPosition = new Vector2(0f, -90f);
    }

    void Update()
    {
        // 죽는 프레임의 입력이 그대로 넘어와 즉시 넘어가는 것을 막는 짧은 유예.
        if (Time.unscaledTime - armedAtUnscaled < 0.4f)
            return;

        if (Input.anyKeyDown || Input.GetMouseButtonDown(0))
        {
            Time.timeScale = cachedTimeScale <= 0f ? 1f : cachedTimeScale;
            instance = null;
            SceneManager.LoadScene(TitleSceneName);
            // DontDestroyOnLoad 오버레이라 씬 로드만으로는 안 사라짐 — 직접 제거.
            Destroy(gameObject);
        }
    }

    static RectTransform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
