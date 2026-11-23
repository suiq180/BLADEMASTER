using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬에 GameOverManager/패널이 없어도 동작하는 런타임 게임오버 오버레이.
/// PlayerController.Die()에서 참조가 비어 있을 때 폴백으로 호출한다.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    const string TitleSceneName = "TitleScene";
    const string GameSceneName = "GameScene";

    static GameOverScreen instance;
    static Sprite s_whiteSprite;

    float armedAtUnscaled;
    float cachedTimeScale = 1f;
    CanvasGroup buttonGroup;

    // 씬이 바뀌어도 남는 오브젝트라, 버튼 말고 다른 경로(부스 모드 자동 복귀)로 지워져도 다음 게임오버가 뜨게
    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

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
        bgImg.sprite = WhiteSprite();
        bgImg.color = new Color(0f, 0f, 0f, 0.82f);
        Stretch(bg);

        TMP_FontAsset font = HudFontResolver.GetFont();

        var panel = NewChild(canvasGo.transform, "Panel");
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = WhiteSprite();
        panelImg.color = new Color(0.1f, 0.05f, 0.07f, 0.97f);
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(640f, 440f);

        TmpLabel(panel, font, "GAME OVER", 60, FontStyles.Bold, TextAlignmentOptions.Center,
            new Color(0.95f, 0.22f, 0.22f), new Vector2(0f, 130f), new Vector2(560f, 80f));

        StageManager sm = Object.FindAnyObjectByType<StageManager>();
        string campaign = sm != null ? sm.CampaignDisplayName : "";
        int kills = sm != null ? sm.CurrentKillCount : 0;
        int level = RunLevelState.Level;
        string label = string.IsNullOrEmpty(campaign) ? "" : campaign + "\n";
        string statsStr = $"{label}처치 {kills}  ·  레벨 {level}";

        TmpLabel(panel, font, statsStr, 26, FontStyles.Normal, TextAlignmentOptions.Center,
            new Color(0.85f, 0.85f, 0.85f), new Vector2(0f, 20f), new Vector2(560f, 100f));

        buttonGroup = panel.gameObject.AddComponent<CanvasGroup>();
        buttonGroup.interactable = false;

        MakeButton(panel, font, "다시하기", new Vector2(-150f, -150f), () =>
        {
            Time.timeScale = cachedTimeScale <= 0f ? 1f : cachedTimeScale;
            instance = null;
            // 전투밸런스 §7.1: 죽은 스테이지가 아니라 스테이지 1부터 새 런(레벨 1로 스테이지 3에 들어가지 않게)
            RunSessionState.BeginNewRun();
            SceneManager.LoadScene(GameSceneName);
            Destroy(gameObject);
        });

        MakeButton(panel, font, "타이틀로", new Vector2(150f, -150f), () =>
        {
            Time.timeScale = cachedTimeScale <= 0f ? 1f : cachedTimeScale;
            instance = null;
            SceneManager.LoadScene(TitleSceneName);
            Destroy(gameObject);
        });

        BoothMode.AttachAutoReturn(gameObject, panel, font, new Vector2(0f, -205f));   // 부스 모드: 10초 뒤 타이틀
    }

    void Update()
    {
        // 죽는 프레임의 입력이 그대로 넘어와 바로 버튼이 눌리는 것을 막는 짧은 유예.
        if (buttonGroup != null && !buttonGroup.interactable && Time.unscaledTime - armedAtUnscaled >= 0.4f)
            buttonGroup.interactable = true;
    }

    static RectTransform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static TMP_Text TmpLabel(Transform parent, TMP_FontAsset font, string text, float size, FontStyles style,
        TextAlignmentOptions align, Color color, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.text = text;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return t;
    }

    static void MakeButton(Transform parent, TMP_FontAsset font, string label, Vector2 anchoredPos,
        UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(260f, 64f);

        Image bg = go.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.22f, 0.1f, 0.12f, 0.95f);

        Button btn = go.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.2f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
        go.AddComponent<ButtonHoverScale>();

        TMP_Text text = TmpLabel(go.transform, font, label, 28, FontStyles.Bold, TextAlignmentOptions.Center,
            Color.white, Vector2.zero, new Vector2(260f, 64f));
        text.raycastTarget = false;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite WhiteSprite()
    {
        if (s_whiteSprite != null) return s_whiteSprite;
        Texture2D tex = Texture2D.whiteTexture;
        s_whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect);
        return s_whiteSprite;
    }
}
