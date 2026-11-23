using System;
using System.Text;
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
    public string bossRoleLabel = "최종 보스";
    public string difficultyLabel = "보통";
    public string[] rewardPreviewLines = { "스탯 보너스", "스킬 강화" };
    [Tooltip("Resources 경로(확장자 제외). 예: BM/StageSelectPreviews/stage0_ruins")]
    public string previewResourcesPath = "";
}

/// <summary>스테이지 선택 UI — 각 항목 왼쪽에 맵 미리보기 이미지.</summary>
public class StageSelectController : MonoBehaviour
{
    [SerializeField] string gameSceneName = "GameScene";
    [SerializeField] string titleSceneName = "TitleScene";

    int selectedIndex;
    CampaignStageDefinition[] stages;
    Image[] rowHighlights;
    Image[] rowThumbnails;
    Image largePreviewImage;
    TMP_Text detailTitleText;
    TMP_Text detailText;
    TMP_Text footerText;

    void Awake()
    {
        CleanupPersistentRunObjects();
        stages = CreateDefaultStages();
        // 전투밸런스 §7.1: 이번 런에서 고를 수 있는 스테이지(새 런이면 1, 클리어 후면 다음 스테이지)를 기본 선택
        selectedIndex = Mathf.Clamp(RunSessionState.NextStageIndex, 0, stages.Length - 1);
        BuildUi();
        RefreshSelection();
    }

    void Update()
    {
        if (stages == null || stages.Length == 0)
            return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 테스트용: F9 = 모든 스테이지 해금 켜기/끄기. 줄 라벨이 처음에 한 번만 만들어지므로 씬을 다시 불러 갱신.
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
    }

    void Select(int index)
    {
        selectedIndex = Mathf.Clamp(index, 0, stages.Length - 1);
        RefreshSelection();
    }

    void StartRun()
    {
        // 잠긴 스테이지·이번 런에서 이미 깬 스테이지는 시작 불가(§7.1 순서 해금)
        if (!RunSessionState.IsStageSelectable(selectedIndex))
        {
            if (footerText != null)
                footerText.text = RunSessionState.IsStageClearedThisRun(selectedIndex)
                    ? "<color=#FFB080>이번 런에서 이미 클리어한 스테이지입니다</color>"
                    : "<color=#FFB080>이전 스테이지를 클리어하면 열립니다</color>";
            return;
        }
        RunSessionState.OnStageRunStarting();
        RunSessionState.SelectCampaignStage(selectedIndex);
        // 인벤토리·레벨 초기화는 GameSceneRunBootstrap이 단 한 곳에서 결정(죽음=초기화/클리어=유지, 2026-09-30).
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
        for (int i = 0; i < rowHighlights.Length; i++)
        {
            bool on = i == selectedIndex;
            rowHighlights[i].color = on
                ? new Color(0.32f, 0.48f, 0.62f, 0.95f)
                : new Color(0.14f, 0.16f, 0.2f, 0.82f);
        }

        CampaignStageDefinition stage = stages[selectedIndex];
        // large preview refreshed via stored path in ApplyPreviewImage calls from row setup
        if (largePreviewImage != null)
        {
            RectTransform largeFrame = largePreviewImage.transform.parent as RectTransform;
            if (largeFrame != null)
                ApplyPreviewImage(largePreviewImage, largeFrame, stage.previewResourcesPath, new Vector2(12f, 12f));
        }

        if (rowThumbnails != null)
        {
            for (int i = 0; i < rowThumbnails.Length && i < stages.Length; i++)
            {
                RectTransform frame = rowThumbnails[i].transform.parent as RectTransform;
                if (frame != null)
                    ApplyPreviewImage(rowThumbnails[i], frame, stages[i].previewResourcesPath, new Vector2(8f, 8f));
                // 잠김·클리어 스테이지 썸네일은 어둡게(§7.1)
                rowThumbnails[i].color = RunSessionState.IsStageSelectable(i) ? Color.white : new Color(0.55f, 0.55f, 0.6f, 1f);
            }
        }

        if (detailTitleText != null)
            detailTitleText.text = stage.displayName + StatusSuffix(selectedIndex);
        if (detailText != null)
            detailText.text = BuildDetailText(stage);
        if (footerText != null)
            footerText.text = FooterHintText;
    }

    const string FooterHint = "1·2·3 또는 ↑↓ 선택   ·   Enter 시작   ·   Esc 타이틀";

    static string FooterHintText => RunSessionState.DebugUnlockAllStages
        ? FooterHint + "   ·   <color=#FFD27A>[테스트] 전체 해금 중 — F9 끄기</color>"
        : FooterHint;

    static string StatusSuffix(int index) =>
        RunSessionState.IsStageClearedThisRun(index) ? "  <size=70%><color=#8FD18F>클리어</color></size>"
        : !RunSessionState.IsStageSelectable(index) ? "  <size=70%><color=#A0A0A0>잠김</color></size>"
        : "";

    static string BuildDetailText(CampaignStageDefinition stage)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(stage.shortDescription))
            sb.AppendLine($"<color=#B8C8D8>{stage.shortDescription}</color>");
        sb.AppendLine();
        sb.AppendLine($"난이도  <b>{stage.difficultyLabel}</b>");
        sb.AppendLine($"보스  <color=#FFD4A8><b>{stage.bossDisplayName}</b></color>  ({stage.bossRoleLabel})");
        if (stage.rewardPreviewLines != null && stage.rewardPreviewLines.Length > 0)
        {
            sb.AppendLine();
            sb.AppendLine("<color=#9AD4FF><b>보상 미리보기</b></color>");
            for (int i = 0; i < stage.rewardPreviewLines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(stage.rewardPreviewLines[i]))
                    sb.AppendLine($"· {stage.rewardPreviewLines[i]}");
            }
        }

        return sb.ToString();
    }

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

        const float safePad = 28f;
        const float headerH = 96f;
        // 2026-10-14: 마우스로는 시작/타이틀 복귀 수단이 전혀 없어(키보드 Enter/Esc만 동작) 버튼 2개를
        // 넣을 공간 확보 차 기존 68에서 확장.
        const float footerH = 110f;

        var root = CreatePanel(canvasGo.transform, "Root", Vector2.zero, Vector2.one,
            new Vector2(safePad, safePad), new Vector2(-safePad, -safePad),
            new Color(0.05f, 0.07f, 0.1f, 0.94f));

        CreateTmp(root, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -headerH), new Vector2(-24f, 0f),
            56f, "스테이지 선택", TextAlignmentOptions.Center, FontStyles.Bold);

        var listPanel = CreatePanel(root, "StageList", new Vector2(0f, 0f), new Vector2(0.42f, 1f),
            new Vector2(20f, footerH), new Vector2(-8f, -headerH), new Color(0.08f, 0.1f, 0.14f, 0.55f));

        rowHighlights = new Image[stages.Length];
        rowThumbnails = new Image[stages.Length];
        const float rowHeight = 118f;
        const float rowGap = 14f;
        const float listTop = 16f;
        for (int i = 0; i < stages.Length; i++)
            rowHighlights[i] = CreateStageRow(listPanel, i, rowHeight, rowGap, listTop, out rowThumbnails[i]);

        var detailPanel = CreatePanel(root, "Detail", new Vector2(0.42f, 0f), new Vector2(1f, 1f),
            new Vector2(8f, footerH), new Vector2(-20f, -headerH), new Color(0.08f, 0.1f, 0.14f, 0.55f));
        detailPanel.gameObject.AddComponent<RectMask2D>();

        const float previewH = 300f;
        var previewFrame = CreatePanel(detailPanel, "PreviewFrame", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(24f, -(24f + previewH)), new Vector2(-24f, -24f), new Color(0.04f, 0.05f, 0.08f, 1f));
        previewFrame.gameObject.AddComponent<RectMask2D>();
        largePreviewImage = CreatePreviewImage(previewFrame, "LargePreview", new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ApplyPreviewImage(largePreviewImage, previewFrame, stages[selectedIndex].previewResourcesPath, new Vector2(12f, 12f));

        const float detailTitleH = 64f;
        detailTitleText = CreateTmp(detailPanel, "DetailTitle", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(24f, -(24f + previewH + 8f + detailTitleH)), new Vector2(-24f, -(24f + previewH + 8f)),
            44f, "", TextAlignmentOptions.Left, FontStyles.Bold);

        detailText = CreateTmp(detailPanel, "DetailBody", new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(24f, 24f), new Vector2(-24f, -(24f + previewH + 8f + detailTitleH)),
            30f, "", TextAlignmentOptions.TopLeft);
        detailText.overflowMode = TextOverflowModes.Overflow;

        footerText = CreateTmp(root, "Footer", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 18f), new Vector2(-24f, footerH),
            24f, FooterHintText,
            TextAlignmentOptions.Right);

        CreateFooterButton(root, "타이틀로", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(170f, 60f),
            new Vector2(24f, 18f), () => SceneManager.LoadScene(titleSceneName));
        CreateFooterButton(root, "시작하기", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(220f, 60f),
            new Vector2(206f, 18f), StartRun);
        CreateFooterButton(root, "튜토리얼", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, 60f),
            new Vector2(444f, 18f), StartTutorial);
    }

    void StartTutorial()
    {
        RunSessionState.BeginTutorialRun();
        SceneManager.LoadScene(gameSceneName);
    }

    static void CreateFooterButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 size, Vector2 bottomLeftOffset, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject($"FooterBtn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0f, 0f);
        rt.sizeDelta = size;
        rt.anchoredPosition = bottomLeftOffset;

        var img = go.GetComponent<Image>();
        img.color = new Color(0.22f, 0.3f, 0.4f, 0.95f);

        var btn = go.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.2f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        CreateTmp(go.transform, "Label", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            28f, label, TextAlignmentOptions.Center, FontStyles.Bold);
    }

    Image CreateStageRow(RectTransform listPanel, int index, float rowHeight, float rowGap, float listTop,
        out Image thumbnail)
    {
        float yTop = -listTop - index * (rowHeight + rowGap);
        float yBottom = yTop - rowHeight;
        // 2026-10-28 버그수정: offsetMin은 아래(y 작은 쪽), offsetMax는 위. 예전엔 반대로 넣어 높이가 음수가 되어
        // 행 배경·이름·선택 강조, 큰 미리보기, 상세 제목이 전부 안 그려지고 있었다(썸네일만 고정 크기라 보임).
        var row = CreatePanel(listPanel, $"StageRow_{index + 1}", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(12, yBottom), new Vector2(-12, yTop), new Color(0.14f, 0.16f, 0.2f, 0.82f));

        var thumbFrame = CreatePanel(row, "ThumbFrame", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(12, -46), new Vector2(200, 46), new Color(0.06f, 0.07f, 0.1f, 1f));
        thumbFrame.gameObject.AddComponent<RectMask2D>();
        thumbnail = CreatePreviewImage(thumbFrame, "Thumb", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        ApplyPreviewImage(thumbnail, thumbFrame, stages[index].previewResourcesPath, new Vector2(8f, 8f));

        string label = $"<b>{index + 1}. {stages[index].displayName}</b>";
        if (RunSessionState.IsStageClearedThisRun(index))
            label += "  <size=75%><color=#8FD18F>클리어</color></size>";
        else if (!RunSessionState.IsStageSelectable(index))
            label += "\n<color=#A0A0A0>[잠김] 앞 스테이지 클리어 시 열림</color>";
        else if (!string.IsNullOrWhiteSpace(stages[index].shortDescription))
            label += $"\n<color=#A8B8C8>{stages[index].shortDescription}</color>";

        CreateTmp(row, "Label", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(212, 8), new Vector2(-10, -8),
            32, label, TextAlignmentOptions.MidlineLeft);

        int captured = index;
        var button = row.gameObject.AddComponent<Button>();
        button.targetGraphic = row.GetComponent<Image>();
        button.onClick.AddListener(() => Select(captured));

        return row.GetComponent<Image>();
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

        var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }

    public static CampaignStageDefinition[] CreateDefaultStages()
    {
        return new[]
        {
            new CampaignStageDefinition
            {
                displayName = "무너진 성벽",
                shortDescription = "해골 위주 · 입문용",
                difficultyLabel = "쉬움",
                bossDisplayName = "강령술사",
                rewardPreviewLines = new[] { "체력 +20", "교차 베기(Q) 습득" },
                previewResourcesPath = "BM/StageSelectPreviews/stage0_ruins"
            },
            new CampaignStageDefinition
            {
                displayName = "어둠의 삼림",
                shortDescription = "Dark Forest · 박쥐·정예",
                difficultyLabel = "보통",
                bossDisplayName = "그림자 마법사",
                rewardPreviewLines = new[] { "원거리 검기(W)", "슬래시 대시(E)" },
                previewResourcesPath = "BM/StageSelectPreviews/stage1_dark_forest"
            },
            new CampaignStageDefinition
            {
                displayName = "사신의 숲",
                shortDescription = "안개 숲 · 고블린·정예",
                difficultyLabel = "어려움",
                bossDisplayName = "대악마",
                rewardPreviewLines = new[] { "검기난무(R)", "공격 속도 +5%" },
                previewResourcesPath = "BM/StageSelectPreviews/stage2_forest"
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
