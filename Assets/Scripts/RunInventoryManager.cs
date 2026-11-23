using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>인벤토리 보기(I, 기본 5칸·최대 8칸) · 가득 찼을 때 웨이브 보상 교체 UI. (M4b: IMGUI → 런타임 uGUI)</summary>
public class RunInventoryManager : MonoBehaviour
{
    public static RunInventoryManager Instance { get; private set; }

    /// <summary>웨이브 보상 인벤 교체 패널이 떠서 Time.timeScale을 0으로 잡고 있는 동안 true.</summary>
    public bool IsSwapModeActive => swapMode;

    /// <summary>인벤토리 보기 패널(I)이 열려있는 동안 true. 2026-10-14: ESC가 일시정지와 겹치면서
    /// PauseManager가 인벤 열려있을 때는 일시정지를 건너뛰게 하는 데 씀(먼저 인벤부터 닫히도록).</summary>
    public bool IsViewOpen => viewOpen;

    bool viewOpen;
    bool swapMode;
    WaveBonusOffer pendingSwapOffer;
    Action onSwapComplete;
    PlayerController cachedPlayer;
    PlayerDualSkillsGH cachedBladeStorm;

    // ── 런타임 uGUI ──
    GameObject uiCanvas;
    GameObject viewRoot;
    GameObject swapRoot;
    TMP_Text viewCountText;
    TMP_Text swapNewOfferText;
    // 행은 코드 최대치(8)만큼 만들고 지금 칸 수만큼만 켠다(2026-11-23 인벤토리 칸 +1).
    readonly TMP_Text[] viewSlotLabels = new TMP_Text[RunInventoryState.MaxSlotCount];
    readonly TMP_Text[] swapSlotLabels = new TMP_Text[RunInventoryState.MaxSlotCount];
    RectTransform viewPanelRect, swapPanelRect;
    TMP_Text viewHeaderText, swapSubText;

    const float RowH = 62f;
    const float RowGap = 10f;

    static readonly KeyCode[] SwapKeys =
        { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8 };
    static readonly KeyCode[] SwapPadKeys =
        { KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8 };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (swapMode)
        {
            if (AttractMode.Active || StageTestLevelBoost.AutoPickRewards) { ConfirmSwap(RunInventoryState.SlotCount - 1); return; }   // 어트랙트 데모·맵 테스트 자동 선택: 마지막 칸과 바로 교체
            for (int k = 0; k < RunInventoryState.SlotCount; k++)
            {
                if (Input.GetKeyDown(SwapKeys[k]) || Input.GetKeyDown(SwapPadKeys[k])) { ConfirmSwap(k); break; }
            }
            return;
        }

        if (SkillTestSession.FreezeWaveProgression) return;

        if (Input.GetKeyDown(KeyCode.I))
            SetViewOpen(!viewOpen);
        else if (viewOpen && Input.GetKeyDown(KeyCode.Escape))
            SetViewOpen(false);
    }

    public static RunInventoryManager Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("[RunInventoryManager]");
        return go.AddComponent<RunInventoryManager>();
    }

    public void BeginSwapAfterWavePick(WaveBonusOffer offer, PlayerController player, PlayerDualSkillsGH bladeStorm,
        Action onCompleted)
    {
        pendingSwapOffer = offer;
        cachedPlayer = player;
        cachedBladeStorm = bladeStorm;
        onSwapComplete = onCompleted;
        swapMode = true;
        viewOpen = false;
        Time.timeScale = 0f;

        EnsureUi();
        if (viewRoot != null) viewRoot.SetActive(false);
        PopulateSwap();
        if (swapRoot != null) swapRoot.SetActive(true);
        if (uiCanvas != null) uiCanvas.SetActive(true);
    }

    void SetViewOpen(bool open)
    {
        viewOpen = open;
        EnsureUi();
        if (open)
            PopulateView();
        if (viewRoot != null) viewRoot.SetActive(open);
        if (uiCanvas != null) uiCanvas.SetActive(open || swapMode);
    }

    void ConfirmSwap(int slotIndex)
    {
        if (!swapMode || slotIndex < 0 || slotIndex >= RunInventoryState.SlotCount) return;

        WaveBonusManager bonus = WaveBonusManager.Ensure();
        RunInventoryState.ReplaceAt(slotIndex, pendingSwapOffer, out WaveBonusOffer previous, out bool hadPrevious,
            out int previousStacks);
        // 버린 칸은 스택까지 통째로 초기화 — 쌓인 횟수만큼 효과를 되돌린다.
        if (hadPrevious)
            for (int i = 0; i < previousStacks; i++)
                bonus.RevokeOffer(previous, cachedPlayer);

        bonus.ApplyOffer(pendingSwapOffer, cachedPlayer, cachedBladeStorm);

        swapMode = false;
        pendingSwapOffer = default;
        Time.timeScale = 1f;

        if (swapRoot != null) swapRoot.SetActive(false);
        if (uiCanvas != null) uiCanvas.SetActive(false);

        Action done = onSwapComplete;
        onSwapComplete = null;
        done?.Invoke();
    }

    static string SlotBody(int index)
    {
        RunInventoryState.InventoryEntry entry = RunInventoryState.GetSlot(index);
        if (!entry.occupied) return "(비어 있음)";

        string label = WaveBonusManager.FormatInventorySlotLabel(entry.offer);
        return entry.EffectiveStacks > 1 ? $"{label}  <color=#FFD27A>x{entry.EffectiveStacks}</color>" : label;
    }

    /// 지금 칸 수만큼만 행을 켜고 패널 높이를 맞춘다.
    static void FitRows(TMP_Text[] labels, RectTransform panel, bool asButtons)
    {
        int count = RunInventoryState.SlotCount;
        for (int i = 0; i < labels.Length; i++)
            if (labels[i] != null) labels[i].transform.parent.gameObject.SetActive(i < count);
        if (panel != null)
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, PanelHeight(count, asButtons));
    }

    static float PanelHeight(int slotCount, bool asButtons) =>
        (asButtons ? 210f : 150f) + slotCount * (RowH + RowGap) + (asButtons ? 24f : 52f);

    void PopulateView()
    {
        FitRows(viewSlotLabels, viewPanelRect, false);
        if (viewHeaderText != null) viewHeaderText.text = $"인벤토리 ({RunInventoryState.SlotCount}칸)";
        for (int i = 0; i < RunInventoryState.SlotCount; i++)
            if (viewSlotLabels[i] != null)
                viewSlotLabels[i].text = $"<b>{i + 1}</b>   {SlotBody(i)}";

        if (viewCountText != null)
            viewCountText.text = $"보유 {RunInventoryState.OccupiedCount} / {RunInventoryState.SlotCount}";
    }

    void PopulateSwap()
    {
        if (swapNewOfferText != null)
            swapNewOfferText.text = "새 보상:  " + WaveBonusManager.FormatOfferLabel(pendingSwapOffer);

        FitRows(swapSlotLabels, swapPanelRect, true);
        if (swapSubText != null) swapSubText.text = $"교체할 칸 1 ~ {RunInventoryState.SlotCount} 키 또는 클릭";

        for (int i = 0; i < RunInventoryState.SlotCount; i++)
        {
            if (swapSlotLabels[i] == null) continue;

            int stacks = RunInventoryState.GetSlot(i).EffectiveStacks;
            string hint = stacks > 1
                ? $"<color=#FF9A7A>← 교체 시 x{stacks} 초기화</color>"
                : "<color=#8FB7FF>← 이 칸으로 교체</color>";
            swapSlotLabels[i].text = $"<b>{i + 1}</b>   {SlotBody(i)}   {hint}";
        }
    }

    // ── UI 구축 ──────────────────────────────────────────────────────────

    void EnsureUi()
    {
        if (uiCanvas != null) return;

        EnsureEventSystem();
        TMP_FontAsset font = HudFontResolver.GetFont();

        var canvasGo = new GameObject("RunInventoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101; // WaveBonusManager 패널(100)보다 살짝 위
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        uiCanvas = canvasGo;

        viewRoot = BuildPanel(canvasGo.transform, font, "ViewPanel", "인벤토리", "I 또는 Esc — 닫기",
            new Color(0f, 0f, 0f, 0.55f), blockRaycast: false, asButtons: false,
            out TMP_Text _, out viewCountText, out viewPanelRect, out viewHeaderText, out TMP_Text _);

        swapRoot = BuildPanel(canvasGo.transform, font, "SwapPanel", "인벤토리가 가득 찼습니다",
            "교체할 칸 키 또는 클릭", new Color(0f, 0f, 0f, 0.72f), blockRaycast: true, asButtons: true,
            out swapNewOfferText, out TMP_Text _, out swapPanelRect, out TMP_Text _, out swapSubText);

        viewRoot.SetActive(false);
        swapRoot.SetActive(false);
        canvasGo.SetActive(false);
    }

    /// <summary>공통 패널 빌더. asButtons=true면 슬롯 행이 클릭 가능한 Button(교체용) → swapSlotLabels 채움,
    /// false면 정적 라벨 → viewSlotLabels 채움.</summary>
    GameObject BuildPanel(Transform parent, TMP_FontAsset font, string name, string title, string sub,
        Color dimColor, bool blockRaycast, bool asButtons,
        out TMP_Text newOfferText, out TMP_Text countText, out RectTransform panelRect, out TMP_Text headerText,
        out TMP_Text subText)
    {
        newOfferText = null;
        countText = null;

        var root = NewChild(parent, name, out RectTransform rootRt);
        Stretch(rootRt);

        var dim = NewChild(root.transform, "Dim", out RectTransform dimRt);
        Stretch(dimRt);
        var dimImg = dim.AddComponent<Image>();
        dimImg.color = dimColor;
        dimImg.raycastTarget = blockRaycast;

        // 행은 최대치만큼 만들고, 보일 때 FitRows가 지금 칸 수로 줄인다.
        int slotCount = RunInventoryState.MaxSlotCount;
        float slotH = RowH;
        float slotGap = RowGap;
        float panelH = PanelHeight(RunInventoryState.SlotCount, asButtons);
        float panelW = asButtons ? 940f : 820f;

        var panel = NewChild(root.transform, "Panel", out RectTransform panelRt);
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(panelW, panelH);
        panelRt.anchoredPosition = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.98f);
        panelRect = panelRt;

        var accent = NewChild(panel.transform, "TopAccent", out RectTransform accRt);
        accRt.anchorMin = new Vector2(0f, 1f);
        accRt.anchorMax = new Vector2(1f, 1f);
        accRt.pivot = new Vector2(0.5f, 1f);
        accRt.sizeDelta = new Vector2(0f, 6f);
        accRt.anchoredPosition = Vector2.zero;
        accent.AddComponent<Image>().color = new Color(0.35f, 0.95f, 1f, 1f);

        var header = NewTmp(panel.transform, "Header", font, 36, FontStyles.Bold, TextAlignmentOptions.TopLeft,
            new Color(0.45f, 1f, 1f));
        RectTransform hRt = header.rectTransform;
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.sizeDelta = new Vector2(-56f, 46f);
        hRt.anchoredPosition = new Vector2(0f, -22f);
        header.text = title;
        headerText = header;

        var subT = NewTmp(panel.transform, "Sub", font, 22, FontStyles.Normal, TextAlignmentOptions.TopLeft,
            new Color(0.82f, 0.9f, 1f));
        RectTransform subRt = subT.rectTransform;
        subRt.anchorMin = new Vector2(0f, 1f);
        subRt.anchorMax = new Vector2(1f, 1f);
        subRt.pivot = new Vector2(0.5f, 1f);
        subRt.sizeDelta = new Vector2(-56f, 30f);
        subRt.anchoredPosition = new Vector2(0f, -72f);
        subT.text = sub;
        subText = subT;

        float firstSlotY = asButtons ? -160f : -116f;

        if (asButtons)
        {
            newOfferText = NewTmp(panel.transform, "NewOffer", font, 24, FontStyles.Bold, TextAlignmentOptions.TopLeft,
                new Color(1f, 0.92f, 0.55f));
            RectTransform noRt = newOfferText.rectTransform;
            noRt.anchorMin = new Vector2(0f, 1f);
            noRt.anchorMax = new Vector2(1f, 1f);
            noRt.pivot = new Vector2(0.5f, 1f);
            noRt.sizeDelta = new Vector2(-56f, 34f);
            noRt.anchoredPosition = new Vector2(0f, -110f);
        }

        for (int i = 0; i < slotCount; i++)
        {
            float y = firstSlotY - i * (slotH + slotGap);
            var rowGo = NewChild(panel.transform, $"Slot{i + 1}", out RectTransform rowRt);
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.sizeDelta = new Vector2(-56f, slotH);
            rowRt.anchoredPosition = new Vector2(0f, y);

            var rowImg = rowGo.AddComponent<Image>();
            rowImg.color = new Color(0.12f, 0.16f, 0.22f, asButtons ? 1f : 0.95f);

            var rowLabel = NewTmp(rowGo.transform, "Label", font, 22, FontStyles.Normal, TextAlignmentOptions.Left,
                Color.white);
            RectTransform lRt = rowLabel.rectTransform;
            Stretch(lRt);
            lRt.offsetMin = new Vector2(18f, 4f);
            lRt.offsetMax = new Vector2(-14f, -4f);
            rowLabel.textWrappingMode = TextWrappingModes.Normal;

            if (asButtons)
            {
                var btn = rowGo.AddComponent<Button>();
                btn.targetGraphic = rowImg;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.72f, 0.86f, 1f, 1f);
                colors.pressedColor = new Color(0.5f, 0.62f, 0.78f, 1f);
                colors.selectedColor = new Color(0.72f, 0.86f, 1f, 1f);
                colors.fadeDuration = 0.06f;
                btn.colors = colors;
                int captured = i;
                btn.onClick.AddListener(() => ConfirmSwap(captured));
                swapSlotLabels[i] = rowLabel;
            }
            else
            {
                viewSlotLabels[i] = rowLabel;
            }
        }

        countText = NewTmp(panel.transform, "Count", font, 22, FontStyles.Normal, TextAlignmentOptions.BottomLeft,
            new Color(0.7f, 0.78f, 0.88f));
        RectTransform cRt = countText.rectTransform;
        cRt.anchorMin = new Vector2(0f, 0f);
        cRt.anchorMax = new Vector2(1f, 0f);
        cRt.pivot = new Vector2(0.5f, 0f);
        cRt.sizeDelta = new Vector2(-56f, 30f);
        cRt.anchoredPosition = new Vector2(0f, 16f);
        countText.gameObject.SetActive(!asButtons);

        return root;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
            return;

        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(go);
    }

    static GameObject NewChild(Transform parent, string name, out RectTransform rt)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        rt = (RectTransform)go.transform;
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI NewTmp(Transform parent, string name, TMP_FontAsset font, float size, FontStyles style,
        TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }
}
