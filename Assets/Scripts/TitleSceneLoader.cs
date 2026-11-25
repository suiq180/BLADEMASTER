using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// 타이틀 화면(2026-11-25 개편). 씬의 통짜 타이틀 그림(로고 + 주인공 + "START GAME")은 끄고,
/// 맵 1 배경(천천히 흐름) 위에 로고·주인공(타이틀 그림에서 잘라 낸 Resources/BM/Title/*)·불씨 입자를 깔고
/// 아래 가운데에 큰 "게임 시작"과 보조 버튼(튜토리얼·설정·크레딧)을 둔다.
/// 빈 곳 클릭·Enter·Space도 시작(부스 관람객용, 예전 "클릭하여 시작" 동작 유지).
public class TitleSceneLoader : MonoBehaviour
{
    [Header("스테이지 선택 씬(비우면 바로 게임)")]
    public string stageSelectSceneName = "StageSelectScene";

    [Header("스테이지 선택 없이 바로 갈 게임 씬")]
    public string gameSceneName = "GameScene";

    static readonly Color Accent = new Color(0.95f, 0.77f, 0.42f, 1f);
    static readonly Color TextDim = new Color(0.66f, 0.73f, 0.8f, 1f);
    static readonly Color SecondaryBg = new Color(0.1f, 0.13f, 0.18f, 0.85f);

    Transform settingsCanvasTf;
    RectTransform backdropRt, heroRt, logoRt;
    TMP_Text startHint;
    Vector2 heroBasePos, logoBasePos;
    float backdropBaseScale = 1f;
    readonly List<(RectTransform rt, Image img, float speed, float phase)> embers = new List<(RectTransform, Image, float, float)>();
    bool leaving;

    void Start()
    {
        HideLegacyTitleArt();
        BuildUi();
    }

    /// 씬에 배치된 예전 타이틀 그림(SpriteRenderer)을 끈다 — 씬 파일은 그대로 두고 런타임에만.
    static void HideLegacyTitleArt()
    {
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.sprite != null && sr.sprite.name.StartsWith("BladeMaster Title"))
                sr.enabled = false;
    }

    void BuildUi()
    {
        var canvasGo = new GameObject("TitleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        settingsCanvasTf = canvasGo.transform;
        var root = (RectTransform)canvasGo.transform;

        // 배경: 맵 1 그림(화면을 꽉 채우고 천천히 좌우로 흐름) + 어두운 막 + 위·아래 그라데이션
        var bgFrame = Panel(root, "BgFrame", new Color(0.03f, 0.04f, 0.06f, 1f));
        bgFrame.gameObject.AddComponent<RectMask2D>();
        Sprite bgSprite = LoadSprite("BM/StageSelectPreviews/map1_preview");
        if (bgSprite != null)
        {
            var bgImg = NewImage(bgFrame, "Backdrop", bgSprite, Color.white);
            backdropRt = bgImg.rectTransform;
            backdropRt.anchorMin = backdropRt.anchorMax = new Vector2(0.5f, 0.5f);
            Canvas.ForceUpdateCanvases();
            Vector2 frame = root.rect.size;
            backdropRt.sizeDelta = bgSprite.rect.size;
            backdropBaseScale = Mathf.Max(frame.x / bgSprite.rect.width, frame.y / bgSprite.rect.height) * 1.08f;   // 흐를 여유 8%
            backdropRt.localScale = Vector3.one * backdropBaseScale;
        }
        Panel(root, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.5f)).GetComponent<Image>().raycastTarget = false;
        Gradient(root, "BottomShade", new Vector2(0f, 0f), new Vector2(1f, 0f), 520f, new Color(0.02f, 0.03f, 0.05f, 0.95f), true);
        Gradient(root, "TopShade", new Vector2(0f, 1f), new Vector2(1f, 1f), 360f, new Color(0.02f, 0.03f, 0.05f, 0.85f), false);

        // 불씨 입자(아래에서 위로 천천히)
        var rng = new System.Random(7);
        for (int i = 0; i < 28; i++)
        {
            var img = NewImage(root, "Ember", null, new Color(1f, 0.75f, 0.4f, 0f));
            float s = 3f + (float)rng.NextDouble() * 4f;
            img.rectTransform.sizeDelta = new Vector2(s, s);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2((float)rng.NextDouble(), 0f);
            embers.Add((img.rectTransform, img, 30f + (float)rng.NextDouble() * 50f, (float)rng.NextDouble()));
        }

        // 주인공(가운데, 살짝 위아래로)
        Sprite hero = LoadSprite("BM/Title/title_hero");
        if (hero != null)
        {
            var img = NewImage(root, "Hero", hero, Color.white);
            heroRt = img.rectTransform;
            heroRt.anchorMin = heroRt.anchorMax = new Vector2(0.5f, 0.5f);
            float h = 400f;
            heroRt.sizeDelta = new Vector2(h * hero.rect.width / hero.rect.height, h);
            heroBasePos = new Vector2(0f, 10f);
            heroRt.anchoredPosition = heroBasePos;
        }

        // 로고(위) + 부제
        Sprite logo = LoadSprite("BM/Title/title_logo");
        if (logo != null)
        {
            var img = NewImage(root, "Logo", logo, Color.white);
            logoRt = img.rectTransform;
            logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 1f);
            logoRt.pivot = new Vector2(0.5f, 1f);
            float w = 1100f;
            logoRt.sizeDelta = new Vector2(w, w * logo.rect.height / logo.rect.width);
            logoBasePos = new Vector2(0f, -86f);
            logoRt.anchoredPosition = logoBasePos;
        }
        var sub = Text(root, "Subtitle", "검 하나로 세 개의 맵을 돌파하라", 30f, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(1200f, 50f));
        sub.color = Accent;
        sub.characterSpacing = 6f;

        // 아래: 게임 시작(크게) + 보조 버튼 줄
        var start = Button(root, "게임 시작", new Vector2(0.5f, 0f), new Vector2(0f, 196f), new Vector2(440f, 88f), Accent,
            new Color(0.12f, 0.09f, 0.04f, 1f), 38f, StartGame);
        start.gameObject.AddComponent<ButtonHoverScale>();
        startHint = Text(root, "StartHint", "Enter 또는 클릭", 22f, FontStyles.Normal, TextAlignmentOptions.Center);
        Place(startHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(600f, 36f));   // 시작 버튼 아래(버튼 밑변 152)
        startHint.color = TextDim;

        float rowY = 60f, bw = 190f, gap = 18f;
        float x0 = -(bw * 3 + gap * 2) * 0.5f + bw * 0.5f;
        Button(root, "튜토리얼", new Vector2(0.5f, 0f), new Vector2(x0, rowY), new Vector2(bw, 56f), SecondaryBg, Color.white, 24f, StartTutorial)
            .gameObject.AddComponent<ButtonHoverScale>();
        Button(root, "설정", new Vector2(0.5f, 0f), new Vector2(x0 + bw + gap, rowY), new Vector2(bw, 56f), SecondaryBg, Color.white, 24f,
            () => SettingsPanelFactory.Build(settingsCanvasTf, HudFontResolver.GetFont(), null)).gameObject.AddComponent<ButtonHoverScale>();
        // 보완목록 UI-9: 크레딧(Eder Muniz·KinoBloom MIT·chierit CC BY 등 필수 표기)
        Button(root, "크레딧", new Vector2(0.5f, 0f), new Vector2(x0 + (bw + gap) * 2, rowY), new Vector2(bw, 56f), SecondaryBg, Color.white, 24f,
            () => CreditsPanelFactory.Build(settingsCanvasTf, HudFontResolver.GetFont(), null)).gameObject.AddComponent<ButtonHoverScale>();

        // 보완목록 BD-7: 우하단 버전
        var ver = Text(root, "VersionLabel", "v" + Application.version, 22f, FontStyles.Normal, TextAlignmentOptions.BottomRight);
        Place(ver.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 18f), new Vector2(300f, 36f), new Vector2(1f, 0f));
        ver.color = new Color(1f, 1f, 1f, 0.5f);

        RefreshBoothLabel();
    }

    TMP_Text boothLabel;

    /// 부스 모드 표시(좌하단) — 켜져 있을 때만 보임. Ctrl+Shift+B로 전환(보완목록 BT-2).
    void RefreshBoothLabel()
    {
        if (boothLabel == null)
        {
            boothLabel = Text((RectTransform)settingsCanvasTf, "BoothLabel", "", 22f, FontStyles.Normal, TextAlignmentOptions.BottomLeft);
            Place(boothLabel.rectTransform, new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(560f, 36f), new Vector2(0f, 0f));
            boothLabel.color = new Color(1f, 0.8f, 0.3f, 0.85f);
        }
        boothLabel.text = BoothMode.Enabled ? $"부스 모드 (스테이지 1 · 웨이브 {BoothMode.NormalWaves} + 보스)" : "";
    }

    void LateUpdate()
    {
        float t = Time.unscaledTime;
        if (backdropRt != null)
            backdropRt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.05f) * 60f, 0f);
        if (heroRt != null)
            heroRt.anchoredPosition = heroBasePos + new Vector2(0f, Mathf.Sin(t * 1.4f) * 8f);
        if (logoRt != null)
            logoRt.anchoredPosition = logoBasePos + new Vector2(0f, Mathf.Sin(t * 0.9f + 1f) * 3f);
        if (startHint != null)
            startHint.alpha = 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(t * 1.6f));

        float screenH = ((RectTransform)settingsCanvasTf).rect.height;
        foreach (var e in embers)
        {
            // 0~1 진행(아래 → 위), 진행에 따라 나타났다 사라짐
            float p = Mathf.Repeat(e.phase + t * e.speed / screenH, 1f);
            e.rt.anchoredPosition = new Vector2(Mathf.Sin((t + e.phase * 10f) * 0.8f) * 20f, p * screenH);
            var c = e.img.color;
            c.a = Mathf.Sin(p * Mathf.PI) * 0.7f;
            e.img.color = c;
        }
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKey(KeyCode.LeftShift) && Input.GetKeyDown(KeyCode.B))
        {
            BoothMode.Toggle();
            RefreshBoothLabel();
            return;
        }

        // 마우스로 누른 버튼이 선택된 채 남아 Enter/Space에 한 번 더 눌리지 않게(키보드는 아래에서 직접 처리)
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null)
            es.SetSelectedGameObject(null);

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            if (!SettingsOrCreditsOpen())
                StartGame();
            return;
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        // 버튼·설정 패널 위 클릭은 각자 처리 — 빈 곳 클릭만 시작(부스 관람객용)
        if (es != null && es.IsPointerOverGameObject())
            return;
        StartGame();
    }

    /// 설정·크레딧 패널이 열려 있으면 Enter/Space로 시작하지 않음(패널 이름은 SettingsPanelFactory·CreditsPanelFactory가 정함).
    bool SettingsOrCreditsOpen()
    {
        foreach (Transform child in settingsCanvasTf)
        {
            string n = child.name;
            if (child.gameObject.activeInHierarchy && (n == "SettingsPanel_Runtime" || n == "CreditsPanel_Runtime"))
                return true;
        }
        return false;
    }

    void StartGame()
    {
        if (leaving) return;
        leaving = true;
        RunSessionState.Clear();
        // 인벤토리·레벨 초기화 여부는 GameSceneRunBootstrap이 RunSessionState.PendingProgressReset을
        // 보고 단 한 곳에서 결정한다(죽음=초기화/클리어=유지, 2026-09-30) — 여기서 미리 비우지 않음.
        if (WaveBonusManager.Instance != null)
            WaveBonusManager.Instance.ForceAbortSelection();

        // 2026-10-28: 튜토리얼을 아직 안 끝냈으면 스테이지 선택 전에 튜토리얼부터(끝나면 스테이지 선택으로 이동).
        if (!TutorialWaveController.IsDone)
        {
            RunSessionState.BeginTutorialRun();
            SceneManager.LoadScene(gameSceneName);
        }
        else if (!string.IsNullOrWhiteSpace(stageSelectSceneName))
            SceneManager.LoadScene(stageSelectSceneName);
        else
            SceneManager.LoadScene(gameSceneName);
    }

    void StartTutorial()
    {
        if (leaving) return;
        leaving = true;
        RunSessionState.BeginTutorialRun();
        SceneManager.LoadScene(gameSceneName);
    }

    // ───────── UI 도우미 ─────────

    static Sprite LoadSprite(string resourcesPath)
    {
        var tex = Resources.Load<Texture2D>(resourcesPath);
        return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
    }

    static RectTransform Panel(RectTransform parent, string name, Color color)
    {
        var img = NewImage(parent, name, null, color);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Sprite s_gradient;

    /// 가장자리에서 안쪽으로 옅어지는 띠(fromBottom = 아래 가장자리가 진함).
    static void Gradient(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float height, Color color, bool fromBottom)
    {
        if (s_gradient == null)
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, new Color(1f, 1f, 1f, 1f - y / 63f));
            tex.Apply();
            s_gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
        }
        var img = NewImage(parent, name, s_gradient, color);
        var rt = img.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, fromBottom ? 0f : 1f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = Vector2.zero;
        if (!fromBottom) rt.localScale = new Vector3(1f, -1f, 1f);   // 위쪽 띠는 뒤집어서 위가 진하게
    }

    static TMP_Text Text(RectTransform parent, string name, string text, float size, FontStyles style, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = HudFontResolver.GetFont();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? new Vector2(0.5f, anchor.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static Button Button(RectTransform parent, string label, Vector2 anchor, Vector2 centerPos, Vector2 size, Color bg, Color fg,
        float fontSize, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = centerPos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = bg;

        var btn = go.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
        btn.colors = colors;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(onClick);

        var t = Text(rt, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
        t.color = fg;
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return btn;
    }
}
