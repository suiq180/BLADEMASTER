using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public class CampaignStageDefinition
{
    public string displayName = "스테이지";
    [TextArea(2, 4)] public string shortDescription = "";
    public string bossDisplayName = "스켈레톤 보스";
    public string bossRoleLabel = "맵 보스";
    public string difficultyLabel = "보통";
    [Tooltip("(미사용) 예전 보상 미리보기 — 보상은 레벨업 3택으로 바뀜")]
    public string[] rewardPreviewLines = Array.Empty<string>();
    [Tooltip("Resources 경로(확장자 제외). 예: BM/StageSelectPreviews/map1_preview")]
    public string previewResourcesPath = "";
    [Tooltip("Resources 경로(확장자 제외). 보스 대기 모션 첫 프레임")]
    public string bossPortraitPath = "";
    [Tooltip("카드에 보여 줄 주요 등장 몹")]
    public string enemiesLine = "";
}

/// <summary>스테이지 선택 UI(2026-11-25 개편) — 맵 카드 3장(맵 그림 + 보스 그림 + 난이도·등장 몹 + 잠금/클리어),
/// 선택한 맵 그림을 배경에 깔고, 아래 가운데에 큰 시작 버튼. 선택된 카드를 한 번 더 누르면 시작.</summary>
public class StageSelectController : MonoBehaviour
{
    [SerializeField] string gameSceneName = "GameScene";
    [SerializeField] string titleSceneName = "TitleScene";

    static readonly Color Accent = new Color(0.95f, 0.77f, 0.42f, 1f);        // 선택 테두리·시작 버튼
    static readonly Color CardEdge = new Color(0.17f, 0.21f, 0.27f, 1f);
    static readonly Color CardFill = new Color(0.055f, 0.08f, 0.11f, 1f);
    static readonly Color TextDim = new Color(0.62f, 0.69f, 0.77f, 1f);

    class Card
    {
        public RectTransform root;
        public Image edge;
        public CanvasGroup group;
    }

    int selectedIndex;
    CampaignStageDefinition[] stages;
    Card[] cards;
    Image backdrop;
    RectTransform backdropFrame;
    Image startButtonBg;
    TMP_Text startButtonLabel;
    TMP_Text footerText;
    static Sprite s_gradient;

    void Awake()
    {
        CleanupPersistentRunObjects();
        stages = CreateDefaultStages();
        // 전투밸런스 §7.1: 이번 런에서 고를 수 있는 스테이지(새 런이면 1, 클리어 후면 다음 스테이지)를 기본 선택
        selectedIndex = Mathf.Clamp(RunSessionState.NextStageIndex, 0, stages.Length - 1);
        BuildUi();
        RefreshSelection();
        for (int i = 0; i < cards.Length; i++)
        {
            float s = i == selectedIndex ? 1f : 0.94f;
            cards[i].root.localScale = new Vector3(s, s, 1f);
        }
    }

    void Update()
    {
        if (stages == null || stages.Length == 0)
            return;

        // 키보드는 아래에서 직접 처리한다. 마우스로 누른 버튼이 선택된 채 남으면 Enter/Space가 그 버튼까지
        // 한 번 더 눌러(맵 시작 + 튜토리얼 등) 씬이 두 번 바뀔 수 있어서, UI 선택은 매 프레임 비운다.
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null)
            es.SetSelectedGameObject(null);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 테스트용: F9 = 모든 스테이지 해금 켜기/끄기. 카드가 처음에 한 번만 만들어지므로 씬을 다시 불러 갱신.
        if (Input.GetKeyDown(KeyCode.F9))
        {
            RunSessionState.DebugUnlockAllStages = !RunSessionState.DebugUnlockAllStages;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }
#endif

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Select(0);
        if (stages.Length > 1 && (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))) Select(1);
        if (stages.Length > 2 && (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))) Select(2);

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow))
            Select((selectedIndex - 1 + stages.Length) % stages.Length);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            Select((selectedIndex + 1) % stages.Length);

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            StartRun();

        if (Input.GetKeyDown(KeyCode.Escape))
            SceneManager.LoadScene(titleSceneName);

        // 선택된 카드는 살짝 크게(부드럽게)
        for (int i = 0; i < cards.Length; i++)
        {
            float target = i == selectedIndex ? 1f : 0.94f;
            float next = Mathf.MoveTowards(cards[i].root.localScale.x, target, Time.unscaledDeltaTime * 0.8f);
            cards[i].root.localScale = new Vector3(next, next, 1f);
        }
    }

    void Select(int index)
    {
        selectedIndex = Mathf.Clamp(index, 0, stages.Length - 1);
        RefreshSelection();
    }

    void OnCardClicked(int index)
    {
        if (index == selectedIndex) StartRun();   // 선택된 카드를 한 번 더 누르면 시작
        else Select(index);
    }

    void StartRun()
    {
        // 잠긴 스테이지·이번 런에서 이미 깬 스테이지는 시작 불가(§7.1 순서 해금)
        if (!RunSessionState.IsStageSelectable(selectedIndex))
        {
            if (footerText != null)
                footerText.text = RunSessionState.IsStageClearedThisRun(selectedIndex)
                    ? "<color=#FFB080>이번 런에서 이미 클리어한 맵이에요</color>"
                    : "<color=#FFB080>앞 맵을 클리어하면 열려요</color>";
            return;
        }
        RunSessionState.OnStageRunStarting();
        RunSessionState.SelectCampaignStage(selectedIndex);
        // 인벤토리·레벨 초기화는 GameSceneRunBootstrap이 단 한 곳에서 결정(죽음=초기화/클리어=유지, 2026-09-30).
        SceneManager.LoadScene(gameSceneName);
    }

    void StartTutorial()
    {
        RunSessionState.BeginTutorialRun();
        SceneManager.LoadScene(gameSceneName);
    }

    static void CleanupPersistentRunObjects()
    {
        if (RunInventoryManager.Instance != null)
            Destroy(RunInventoryManager.Instance.gameObject);
        if (WaveBonusManager.Instance != null)
            Destroy(WaveBonusManager.Instance.gameObject);
        var hud = UnityEngine.Object.FindAnyObjectByType<GameHudRoot>();
        if (hud != null)
            Destroy(hud.gameObject);
    }

    void RefreshSelection()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            bool on = i == selectedIndex;
            cards[i].edge.color = on ? Accent : CardEdge;
            cards[i].group.alpha = on ? 1f : 0.72f;
        }

        // 배경: 선택한 맵 그림을 어둡게 깔기
        if (backdrop != null)
            ApplyPreviewImage(backdrop, backdropFrame, stages[selectedIndex].previewResourcesPath, Vector2.zero);

        bool canStart = RunSessionState.IsStageSelectable(selectedIndex);
        if (startButtonBg != null)
            startButtonBg.color = canStart ? Accent : new Color(0.25f, 0.28f, 0.33f, 1f);
        if (startButtonLabel != null)
        {
            startButtonLabel.text = canStart ? $"맵 {selectedIndex + 1} 시작"
                : RunSessionState.IsStageClearedThisRun(selectedIndex) ? "클리어함" : "잠김";
            startButtonLabel.color = canStart ? new Color(0.12f, 0.09f, 0.04f, 1f) : new Color(0.7f, 0.72f, 0.76f, 1f);
        }

        if (footerText != null)
            footerText.text = FooterHintText;
    }

    const string FooterHint = "←→ 또는 1·2·3 선택   ·   Enter 시작   ·   Esc 타이틀";

    static string FooterHintText => RunSessionState.DebugUnlockAllStages
        ? FooterHint + "\n<color=#FFD27A>[테스트] 전체 해금 중 — F9 끄기</color>"
        : FooterHint;

    void BuildUi()
    {
        EnsureEventSystem();

        var canvasGo = new GameObject("StageSelectCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 배경: 선택한 맵 그림 + 어두운 막
        var root = CreatePanel(canvasGo.transform, "Root", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0.03f, 0.04f, 0.06f, 1f));
        root.gameObject.AddComponent<RectMask2D>();
        backdropFrame = root;
        backdrop = CreatePreviewImage(root, "Backdrop", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        CreatePanel(root, "BackdropDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0.02f, 0.03f, 0.05f, 0.8f)).GetComponent<Image>().raycastTarget = false;

        // 머리말
        CreateTmp(root, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -120f), new Vector2(0f, -28f),
            62f, "스테이지 선택", TextAlignmentOptions.Center, FontStyles.Bold);
        var sub = CreateTmp(root, "Subtitle", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -164f), new Vector2(0f, -116f),
            26f, "한 런 = 맵 1 → 2 → 3   ·   레벨과 스킬이 다음 맵으로 이어져요", TextAlignmentOptions.Center);
        sub.color = TextDim;

        // 카드 3장 — 폭은 화면 폭에 맞춤(16:9 = 520, 4:3·16:10처럼 좁으면 줄여서 양옆이 잘리지 않게)
        Canvas.ForceUpdateCanvases();
        float canvasW = ((RectTransform)canvasGo.transform).rect.width;
        if (canvasW <= 1f) canvasW = 1920f;
        const float sideMargin = 60f, cardTop = 196f, cardBottom = 178f;
        float gap = Mathf.Min(56f, canvasW * 0.03f);
        float cardW = Mathf.Min(520f, (canvasW - sideMargin * 2f - gap * (stages.Length - 1)) / stages.Length);
        float totalW = stages.Length * cardW + (stages.Length - 1) * gap;
        cards = new Card[stages.Length];
        for (int i = 0; i < stages.Length; i++)
        {
            float x0 = -totalW * 0.5f + i * (cardW + gap);
            cards[i] = BuildCard(root, i, x0, cardW, cardTop, cardBottom);
        }

        // 아래: 보조 버튼(왼쪽) · 시작(가운데) · 안내(오른쪽)
        CreateButton(root, "타이틀로", new Vector2(0f, 0f), new Vector2(60f, 52f), new Vector2(200f, 66f),
            new Color(0.16f, 0.2f, 0.26f, 0.95f), Color.white, 28f, () => SceneManager.LoadScene(titleSceneName), out _, out _);
        CreateButton(root, "튜토리얼", new Vector2(0f, 0f), new Vector2(280f, 52f), new Vector2(200f, 66f),
            new Color(0.16f, 0.2f, 0.26f, 0.95f), Color.white, 28f, StartTutorial, out _, out _);
        CreateButton(root, "시작", new Vector2(0.5f, 0f), new Vector2(-200f, 44f), new Vector2(400f, 84f),
            Accent, Color.black, 36f, StartRun, out startButtonBg, out startButtonLabel);

        footerText = CreateTmp(root, "Footer", new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(240f, 30f), new Vector2(-60f, 140f),
            22f, FooterHintText, TextAlignmentOptions.MidlineRight);
        footerText.color = TextDim;
    }

    Card BuildCard(RectTransform parent, int index, float x0, float width, float top, float bottom)
    {
        CampaignStageDefinition st = stages[index];
        bool cleared = RunSessionState.IsStageClearedThisRun(index);
        bool locked = !cleared && !RunSessionState.IsStageSelectable(index);

        var card = new Card();
        // 테두리(선택 시 금색). 크기 변화는 가운데 기준
        card.root = CreatePanel(parent, $"Card_{index + 1}", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
            new Vector2(x0, bottom), new Vector2(x0 + width, -top), CardEdge);
        card.root.pivot = new Vector2(0.5f, 0.5f);
        card.root.offsetMin = new Vector2(x0, bottom);
        card.root.offsetMax = new Vector2(x0 + width, -top);
        card.edge = card.root.GetComponent<Image>();
        card.group = card.root.gameObject.AddComponent<CanvasGroup>();
        int captured = index;
        var btn = card.root.gameObject.AddComponent<Button>();
        btn.targetGraphic = card.edge;
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };   // 방향키는 Update에서 카드 선택으로만
        btn.onClick.AddListener(() => OnCardClicked(captured));

        var inner = CreatePanel(card.root, "Inner", Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), CardFill);
        inner.GetComponent<Image>().raycastTarget = false;

        // 맵 그림(위쪽)
        const float previewH = 340f;
        var previewFrame = CreatePanel(inner, "PreviewFrame", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -previewH), Vector2.zero, new Color(0.04f, 0.05f, 0.08f, 1f));
        previewFrame.GetComponent<Image>().raycastTarget = false;
        previewFrame.gameObject.AddComponent<RectMask2D>();
        var preview = CreatePreviewImage(previewFrame, "Preview", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ApplyPreviewImage(preview, previewFrame, st.previewResourcesPath, Vector2.zero);
        // 그림 아래쪽을 카드 색으로 부드럽게
        var fade = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        fade.transform.SetParent(previewFrame, false);
        var fadeRt = (RectTransform)fade.transform;
        fadeRt.anchorMin = new Vector2(0f, 0f);
        fadeRt.anchorMax = new Vector2(1f, 0f);
        fadeRt.offsetMin = Vector2.zero;
        fadeRt.offsetMax = new Vector2(0f, 150f);
        var fadeImg = fade.GetComponent<Image>();
        fadeImg.sprite = GradientSprite();
        fadeImg.color = CardFill;
        fadeImg.raycastTarget = false;

        // 맵 번호·클리어 칩
        Chip(previewFrame, $"MAP {index + 1}", new Vector2(0f, 1f), new Vector2(16f, -16f), new Color(0f, 0f, 0f, 0.6f), Color.white);
        if (cleared)
            Chip(previewFrame, "클리어", new Vector2(1f, 1f), new Vector2(-16f, -16f), new Color(0.22f, 0.55f, 0.3f, 0.95f), Color.white);

        // 보스 그림(오른쪽 아래, 맵 그림과 겹치게)
        Sprite portrait = LoadPreview(st.bossPortraitPath);
        if (portrait != null)
        {
            var pGo = new GameObject("BossPortrait", typeof(RectTransform), typeof(Image));
            pGo.transform.SetParent(inner, false);
            var pRt = (RectTransform)pGo.transform;
            pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 0f);
            pRt.pivot = new Vector2(1f, 0f);
            float h = 300f * Mathf.Min(1f, width / 520f), w = h * portrait.rect.width / portrait.rect.height;   // 좁은 카드면 보스 그림도 같이 줄임
            pRt.sizeDelta = new Vector2(w, h);
            pRt.anchoredPosition = new Vector2(-18f, 150f);
            var pImg = pGo.GetComponent<Image>();
            pImg.sprite = portrait;
            pImg.preserveAspect = true;
            pImg.raycastTarget = false;
            pImg.color = locked ? new Color(0.15f, 0.15f, 0.18f, 1f) : Color.white;   // 잠긴 맵은 실루엣
        }

        // 글자(왼쪽 아래)
        float textTop = -previewH - 6f;
        CreateTmp(inner, "Name", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, textTop - 62f), new Vector2(-24f, textTop),
            44f, st.displayName, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        var desc = CreateTmp(inner, "Desc", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, textTop - 100f), new Vector2(-24f, textTop - 60f),
            24f, st.shortDescription, TextAlignmentOptions.MidlineLeft);
        desc.color = TextDim;

        Chip(inner, st.difficultyLabel, new Vector2(0f, 1f), new Vector2(24f, textTop - 112f), DifficultyColor(st.difficultyLabel),
            new Color(0.08f, 0.06f, 0.04f, 1f));

        string info = $"<color=#9FB3C8>보스</color>  <color=#FFD4A8><b>{st.bossDisplayName}</b></color>  <size=80%><color=#9FB3C8>{st.bossRoleLabel}</color></size>\n"
                    + $"<color=#9FB3C8>등장</color>  {st.enemiesLine}";
        var infoText = CreateTmp(inner, "Info", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 22f), new Vector2(-24f, 108f),
            24f, info, TextAlignmentOptions.BottomLeft);
        infoText.overflowMode = TextOverflowModes.Overflow;

        // 잠금 덮개
        if (locked)
        {
            var veil = CreatePanel(inner, "LockVeil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.015f, 0.025f, 0.62f));
            veil.GetComponent<Image>().raycastTarget = false;
            // 자물쇠·안내는 맵 그림 영역 가운데(아래 맵 이름과 겹치지 않게)
            var lockArea = CreatePanel(veil, "LockArea", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -previewH), Vector2.zero,
                new Color(0f, 0f, 0f, 0.35f));
            lockArea.GetComponent<Image>().raycastTarget = false;
            LockIcon(lockArea, new Vector2(0f, 50f));
            CreateTmp(lockArea, "LockTitle", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -36f), new Vector2(0f, 14f),
                38f, "잠김", TextAlignmentOptions.Center, FontStyles.Bold);
            var lockSub = CreateTmp(lockArea, "LockSub", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -78f), new Vector2(0f, -36f),
                24f, $"맵 {index}을 클리어하면 열려요", TextAlignmentOptions.Center);
            lockSub.color = new Color(0.85f, 0.88f, 0.92f, 1f);
        }

        return card;
    }

    static Color DifficultyColor(string label) => label switch
    {
        "쉬움" => new Color(0.55f, 0.85f, 0.55f, 1f),
        "어려움" => new Color(0.95f, 0.5f, 0.45f, 1f),
        _ => new Color(0.95f, 0.82f, 0.45f, 1f),
    };

    /// 작은 글자 칩(배경 + 글자). corner = 기준 모서리(0/1).
    static void Chip(Transform parent, string text, Vector2 corner, Vector2 offset, Color bg, Color fg)
    {
        var go = new GameObject($"Chip_{text}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = corner;
        rt.pivot = corner;
        rt.anchoredPosition = offset;
        var img = go.GetComponent<Image>();
        img.color = bg;
        img.raycastTarget = false;
        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 4, 4);
        layout.childControlWidth = layout.childControlHeight = true;
        var fit = go.GetComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var label = CreateTmp(go.transform, "Label", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 22f, text,
            TextAlignmentOptions.Center, FontStyles.Bold);
        label.color = fg;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.margin = Vector4.zero;
    }

    /// 자물쇠 모양(고리 + 몸통)을 사각형으로.
    static void LockIcon(Transform parent, Vector2 center)
    {
        Color c = new Color(0.8f, 0.83f, 0.88f, 1f);
        Color hole = new Color(0.03f, 0.04f, 0.06f, 1f);
        void Box(string n, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = center + pos;
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }
        Box("Shackle", new Vector2(0f, 26f), new Vector2(44f, 44f), c);
        Box("ShackleHole", new Vector2(0f, 22f), new Vector2(26f, 36f), hole);
        Box("Body", new Vector2(0f, -4f), new Vector2(64f, 46f), c);
        Box("Keyhole", new Vector2(0f, -4f), new Vector2(8f, 18f), hole);
    }

    static Sprite GradientSprite()
    {
        if (s_gradient != null) return s_gradient;
        var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
            tex.SetPixel(0, y, new Color(1f, 1f, 1f, 1f - y / 63f));   // 아래 불투명 → 위 투명
        tex.Apply();
        s_gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
        return s_gradient;
    }

    static void CreateButton(Transform parent, string label, Vector2 anchor, Vector2 bottomLeft, Vector2 size,
        Color bg, Color fg, float fontSize, UnityEngine.Events.UnityAction onClick, out Image bgImage, out TMP_Text labelText)
    {
        var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0f, 0f);
        rt.sizeDelta = size;
        rt.anchoredPosition = bottomLeft;

        bgImage = go.GetComponent<Image>();
        bgImage.color = bg;

        var btn = go.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
        btn.colors = colors;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };   // 방향키로 포커스가 옮겨 가지 않게
        btn.onClick.AddListener(onClick);

        labelText = CreateTmp(go.transform, "Label", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            fontSize, label, TextAlignmentOptions.Center, FontStyles.Bold);
        labelText.color = fg;
    }

    static Image CreatePreviewImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var img = go.GetComponent<Image>();
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = false;
        return img;
    }

    static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        return rt;
    }

    static TMP_Text CreateTmp(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin,
        Vector2 offsetMax, float fontSize, string text, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        var font = HudFontResolver.GetFont();
        if (font != null)
            tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.text = text;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.richText = true;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.margin = new Vector4(2f, 4f, 2f, 4f);
        return tmp;
    }

    static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null)
            return;

        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }

    public static CampaignStageDefinition[] CreateDefaultStages()
    {
        // 테마·등장 몹·보스는 맵별 몬스터·보스 기획서(2026-11-11) §3
        return new[]
        {
            new CampaignStageDefinition
            {
                displayName = "무너진 성벽",
                shortDescription = "언데드 성터 · 입문",
                difficultyLabel = "쉬움",
                bossDisplayName = "강령술사",
                bossRoleLabel = "맵 보스",
                enemiesLine = "해골 · 정예 해골 · 플라잉아이",
                previewResourcesPath = "BM/StageSelectPreviews/map1_preview",
                bossPortraitPath = "BM/StageSelectPreviews/boss1_portrait",
            },
            new CampaignStageDefinition
            {
                displayName = "어둠의 삼림",
                shortDescription = "늪과 숲 · 개구리 부족",
                difficultyLabel = "보통",
                bossDisplayName = "그림자 마법사",
                bossRoleLabel = "맵 보스",
                enemiesLine = "버섯 · 개구리 부족 · 플라잉아이",
                previewResourcesPath = "BM/StageSelectPreviews/map2_preview",
                bossPortraitPath = "BM/StageSelectPreviews/boss2_portrait",
            },
            new CampaignStageDefinition
            {
                displayName = "사신의 숲",
                shortDescription = "악마의 숲 · 약탈대",
                difficultyLabel = "어려움",
                bossDisplayName = "대악마",
                bossRoleLabel = "최종 보스",
                enemiesLine = "고블린 · 크림슨 고블린 · 독버섯",
                previewResourcesPath = "BM/StageSelectPreviews/map3_preview",
                bossPortraitPath = "BM/StageSelectPreviews/boss3_portrait",
            }
        };
    }

    static void ApplyPreviewImage(Image target, RectTransform frame, string resourcesPath, Vector2 padding)
    {
        if (target == null || frame == null)
            return;

        Sprite sprite = LoadPreview(resourcesPath);
        var cover = UiSpriteCover.Bind(target, frame);
        cover.padding = padding;
        cover.Apply(sprite);
    }

    static Sprite LoadPreview(string resourcesPath)
    {
        if (string.IsNullOrWhiteSpace(resourcesPath))
            return null;

        Texture2D tex = Resources.Load<Texture2D>(resourcesPath);
#if UNITY_EDITOR
        if (tex == null)
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/{resourcesPath}.png");
#endif
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

        Sprite[] slices = Resources.LoadAll<Sprite>(resourcesPath);
        if (slices == null || slices.Length == 0)
        {
            Debug.LogWarning($"[StageSelect] Preview not found: {resourcesPath}");
            return null;
        }

        Sprite best = slices[0];
        float bestArea = best.rect.width * best.rect.height;
        for (int i = 1; i < slices.Length; i++)
        {
            float area = slices[i].rect.width * slices[i].rect.height;
            if (area > bestArea)
            {
                bestArea = area;
                best = slices[i];
            }
        }

        return best;
    }
}
