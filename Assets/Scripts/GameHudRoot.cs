using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 런타임 HUD 루트. 씬의 레거시 Canvas 제거 후 생성되며,
/// WORK_LOG 기준 구성: 한 프레임 지연 재구축, Nanum+폴백 폰트, 좌측 게이지·물약, 상단 웨이브/처치, F1 게이지·F2 스탯/스킬·F3 조작키.
/// </summary>
[DefaultExecutionOrder(-55)]
[DisallowMultipleComponent]
public class GameHudRoot : MonoBehaviour
{
    const string PrefKeyAlwaysHud = "BM_UI_GameHudAlwaysHud";
    const string PrefKeyControls = "BM_UI_GameHudControls";
    const string PrefKeyStatsSkill = "BM_UI_GameHudStatsSkill";
    const string PrefKeySkillTestHudPanel = "BM_UI_SkillTestHudPanel";
    const float LeftHudTopInset = 152f;

    TMP_Text waveText;
    TMP_Text killText;
    TMP_Text pauseHintText;

    Image hpFill;
    Image staminaFill;
    Image potionOverlay;
    TMP_Text potionText;
    Image dashFill;
    Image xpFill;
    TMP_Text levelText;

    RectTransform alwaysHudRt;
    GameObject controlsPanel;
    TMP_Text controlsPanelText;
    GameObject statsSkillPanel;
    TMP_Text statsPanelText;
    TMP_Text skillPanelText;

    PlayerController wiredPlayer;
    StageManager wiredStage;

    GameObject topBarRootGo;
    GameObject staminaRowGameObject;
    GameObject skillSandboxHudRoot;
    TMP_Text skillSandboxReadoutText;

    float nextWireTime = -1f;

    static Sprite s_whiteSprite;

    void Awake()
    {
        StartCoroutine(CoDeferredBuild());
    }

    IEnumerator CoDeferredBuild()
    {
        // 구·신 UI 한 프레임 겹침 방지 (WORK_LOG: yield null 뒤 재구축)
        yield return null;

        DestroyWaveKillDuplicateCanvas();
        BuildHud();
        ApplyAlwaysHudVisible(PlayerPrefs.GetInt(PrefKeyAlwaysHud, 0) == 1);
        // 온보딩: 최초 실행(설정 키 없음)에는 조작키 패널을 켜서 보여주고 그 상태를 저장.
        // 이후엔 플레이어가 F3로 끄고 켠 값을 그대로 따름.
        if (!PlayerPrefs.HasKey(PrefKeyControls))
        {
            PlayerPrefs.SetInt(PrefKeyControls, 1);
            PlayerPrefs.Save();
        }
        ApplyControlsPanelVisible(PlayerPrefs.GetInt(PrefKeyControls, 1) == 1);
        ApplyStatsSkillPanelVisible(PlayerPrefs.GetInt(PrefKeyStatsSkill, 0) == 1);
        if (SkillTestSession.FreezeWaveProgression)
        {
            ApplyControlsPanelVisible(false);
            ApplyStatsSkillPanelVisible(false);
            ConfigureSkillSandboxHud(HudFontResolver.GetFont());
        }

        RefreshLeftHudStack();

        WireReferences(force: true);
        TryEnsurePauseGrayOverlay();

        Canvas.ForceUpdateCanvases();
        if (alwaysHudRt != null && alwaysHudRt.gameObject.activeSelf)
            LayoutRebuilder.ForceRebuildLayoutImmediate(alwaysHudRt);
        if (skillSandboxHudRoot != null && skillSandboxHudRoot.TryGetComponent<RectTransform>(out var sandRt))
            LayoutRebuilder.ForceRebuildLayoutImmediate(sandRt);
    }

    static void DestroyWaveKillDuplicateCanvas()
    {
        var wk = GameObject.Find("Canvas_WaveKill");
        if (wk != null)
            Object.Destroy(wk);
    }

    void Update()
    {
        if (SkillTestSession.FreezeWaveProgression && skillSandboxHudRoot != null)
        {
            if (Input.GetKeyDown(KeyCode.F2))
            {
                bool on = !skillSandboxHudRoot.activeSelf;
                skillSandboxHudRoot.SetActive(on);
                PlayerPrefs.SetInt(PrefKeySkillTestHudPanel, on ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
        else
        {
            if (Input.GetKeyDown(KeyCode.F1))
                ToggleAlwaysHud();
            else if (Input.GetKeyDown(KeyCode.F2))
                ToggleStatsSkillPanel();
            else if (Input.GetKeyDown(KeyCode.F3))
                ToggleControlsPanel();
        }

        if (Time.unscaledTime >= nextWireTime)
        {
            nextWireTime = Time.unscaledTime + 0.5f;
            WireReferences(force: false);
        }
    }

    void LateUpdate()
    {
        if (wiredPlayer != null)
        {
            if (hpFill != null)
                hpFill.fillAmount = Mathf.Clamp01(wiredPlayer.CurrentHealth / Mathf.Max(1f, wiredPlayer.maxHealth));
            if (staminaFill != null)
                staminaFill.fillAmount = Mathf.Clamp01(wiredPlayer.CurrentStamina / Mathf.Max(1f, wiredPlayer.MaxStamina));
            if (statsSkillPanel != null && statsSkillPanel.activeSelf)
            {
                if (statsPanelText != null)
                    statsPanelText.text = BuildStatsText(wiredPlayer);
                if (skillPanelText != null)
                    skillPanelText.text = BuildSkillPanelText(wiredPlayer);
                RebuildStatsSkillPanelLayout();
            }
            if (skillSandboxReadoutText != null && skillSandboxHudRoot != null && skillSandboxHudRoot.activeSelf)
                skillSandboxReadoutText.text = BuildSkillSandboxReadout(wiredPlayer);
        }
        else if (SkillTestSession.FreezeWaveProgression && skillSandboxReadoutText != null && skillSandboxHudRoot != null &&
                 skillSandboxHudRoot.activeSelf)
        {
            skillSandboxReadoutText.text = "플레이어 연결 중…";
        }

        // 레벨/경험치는 RunLevelState(정적) 직접 참조 — 플레이어 연결과 무관하게 갱신.
        if (xpFill != null)
            xpFill.fillAmount = RunLevelState.Progress01;
        if (levelText != null)
            levelText.text = $"Lv.{RunLevelState.Level}";

        // F2 안 눌러도 인벤 슬롯에서 바로 쿨타임이 보이도록(사용자 요청, 2026-09-30).
        if (runInventoryHud != null)
        {
            runInventoryHud.SetPlayer(wiredPlayer);
            runInventoryHud.UpdateCooldowns();
        }
    }

    void BuildHud()
    {
        TMP_FontAsset font = HudFontResolver.GetFont();

        BuildTopBar(font);
        BuildAlwaysHud(font);
        BuildHiddenDashGauge();
        BuildControlsPanel(font);
        BuildStatsSkillPanel(font);
        BuildInventoryBar(font);
    }

    RunInventoryHud runInventoryHud;

    void BuildInventoryBar(TMP_FontAsset font)
    {
        var hud = GetComponent<RunInventoryHud>();
        if (hud == null)
            hud = gameObject.AddComponent<RunInventoryHud>();
        hud.Rebuild(transform, font);
        runInventoryHud = hud;
    }

    void BuildTopBar(TMP_FontAsset font)
    {
        Transform old = transform.Find("TopBarBg");
        if (old != null)
            Destroy(old.gameObject);

        var bgGo = new GameObject("TopBarBg", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 1f);
        bgRt.anchorMax = new Vector2(1f, 1f);
        bgRt.pivot = new Vector2(0.5f, 1f);
        bgRt.sizeDelta = new Vector2(0f, 150f);
        bgRt.anchoredPosition = Vector2.zero;
        Image bg = bgGo.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.02f, 0.04f, 0.08f, 0.75f);
        bg.raycastTarget = false;

        // 1줄: 스테이지·웨이브 / 2줄: 처치·필드 / 3줄: 조작 안내 (가로 겹침 방지)
        waveText = TmpBlock(bgGo.transform, "WaveText", font, 34, FontStyles.Bold, TextAlignmentOptions.Top,
            new Color(0.5f, 0.94f, 1f), wrap: false);
        RectTransform waveRt = waveText.rectTransform;
        waveRt.anchorMin = new Vector2(0.08f, 1f);
        waveRt.anchorMax = new Vector2(0.92f, 1f);
        waveRt.pivot = new Vector2(0.5f, 1f);
        waveRt.anchoredPosition = new Vector2(0f, -4f);
        waveRt.sizeDelta = new Vector2(0f, 40f);
        waveText.overflowMode = TextOverflowModes.Ellipsis;

        killText = TmpBlock(bgGo.transform, "KillText", font, 28, FontStyles.Bold, TextAlignmentOptions.Top,
            Color.white, wrap: false);
        RectTransform killRt = killText.rectTransform;
        killRt.anchorMin = new Vector2(0.06f, 1f);
        killRt.anchorMax = new Vector2(0.94f, 1f);
        killRt.pivot = new Vector2(0.5f, 1f);
        killRt.anchoredPosition = new Vector2(0f, -46f);
        killRt.sizeDelta = new Vector2(0f, 36f);
        killText.overflowMode = TextOverflowModes.Ellipsis;

        pauseHintText = TmpBlock(bgGo.transform, "PauseHintText", font, 24, FontStyles.Normal, TextAlignmentOptions.Top,
            new Color(0.75f, 0.82f, 0.9f, 0.95f), wrap: false);
        RectTransform hintRt = pauseHintText.rectTransform;
        hintRt.anchorMin = new Vector2(0.08f, 1f);
        hintRt.anchorMax = new Vector2(0.92f, 1f);
        hintRt.pivot = new Vector2(0.5f, 1f);
        hintRt.anchoredPosition = new Vector2(0f, -86f);
        hintRt.sizeDelta = new Vector2(0f, 40f);
        pauseHintText.text = SkillTestSession.FreezeWaveProgression
            ? "P 일시정지 · F1 게이지 · F2 스탯/스킬 · F3 조작키 · F5 스탯치트 · F6 몬스터소환 · F9 보스(테스트)"
            : "P 일시정지 · F1 게이지 · F2 스탯/스킬 · F3 조작키 · I 인벤토리";

        // ── 레벨 / 경험치 (TopBar 하단, 항상 표시) ──
        levelText = TmpBlock(bgGo.transform, "LevelText", font, 26, FontStyles.Bold, TextAlignmentOptions.Right,
            new Color(0.55f, 0.95f, 1f), wrap: false);
        RectTransform lvRt = levelText.rectTransform;
        lvRt.anchorMin = new Vector2(1f, 1f);
        lvRt.anchorMax = new Vector2(1f, 1f);
        lvRt.pivot = new Vector2(1f, 1f);
        lvRt.anchoredPosition = new Vector2(-18f, -6f);
        lvRt.sizeDelta = new Vector2(160f, 32f);
        levelText.text = "Lv.1";

        var xpTrackGo = new GameObject("XpTrack", typeof(RectTransform), typeof(Image));
        xpTrackGo.transform.SetParent(bgGo.transform, false);
        RectTransform xpTrackRt = xpTrackGo.GetComponent<RectTransform>();
        xpTrackRt.anchorMin = new Vector2(0f, 1f);
        xpTrackRt.anchorMax = new Vector2(1f, 1f);
        xpTrackRt.pivot = new Vector2(0.5f, 1f);
        xpTrackRt.offsetMin = new Vector2(40f, 0f);
        xpTrackRt.offsetMax = new Vector2(-40f, 0f);
        xpTrackRt.sizeDelta = new Vector2(xpTrackRt.sizeDelta.x, 10f);
        xpTrackRt.anchoredPosition = new Vector2(0f, -132f);
        Image xpTrack = xpTrackGo.GetComponent<Image>();
        xpTrack.sprite = WhiteSprite();
        xpTrack.color = new Color(0.10f, 0.12f, 0.16f, 0.9f);
        xpTrack.raycastTarget = false;

        var xpFillGo = new GameObject("XpFill", typeof(RectTransform), typeof(Image));
        xpFillGo.transform.SetParent(xpTrackGo.transform, false);
        RectTransform xpFillRt = xpFillGo.GetComponent<RectTransform>();
        xpFillRt.anchorMin = Vector2.zero;
        xpFillRt.anchorMax = Vector2.one;
        xpFillRt.offsetMin = Vector2.zero;
        xpFillRt.offsetMax = Vector2.zero;
        xpFill = xpFillGo.GetComponent<Image>();
        xpFill.sprite = WhiteSprite();
        xpFill.color = new Color(0.55f, 0.9f, 1f, 1f);
        xpFill.raycastTarget = false;
        xpFill.type = Image.Type.Filled;
        xpFill.fillMethod = Image.FillMethod.Horizontal;
        xpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        xpFill.fillAmount = 0f;

        topBarRootGo = bgGo;
    }

    void BuildAlwaysHud(TMP_FontAsset font)
    {
        Transform old = transform.Find("AlwaysHud");
        if (old != null)
            Destroy(old.gameObject);

        var root = new GameObject("AlwaysHud", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        alwaysHudRt = root.GetComponent<RectTransform>();
        alwaysHudRt.anchorMin = new Vector2(0f, 1f);
        alwaysHudRt.anchorMax = new Vector2(0f, 1f);
        alwaysHudRt.pivot = new Vector2(0f, 1f);
        alwaysHudRt.anchoredPosition = new Vector2(8f, -LeftHudTopInset);
        alwaysHudRt.sizeDelta = new Vector2(600f, 0f);

        var vlg = root.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(6, 8, 4, 8);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var rootLe = root.AddComponent<LayoutElement>();
        rootLe.minWidth = 560f;
        rootLe.preferredWidth = 600f;

        hpFill = CreateLabeledGaugeBar(root.transform, font, "체력", new Color(0.9f, 0.35f, 0.45f));
        staminaFill = CreateLabeledGaugeBar(root.transform, font, "스태미나", new Color(0.35f, 0.92f, 0.46f));
        staminaRowGameObject = staminaFill.transform.parent.parent.gameObject;

        MkVerticalSpacer(root.transform, 4f);

        potionText = TmpBlock(root.transform, "PotionText", font, 26, FontStyles.Bold, TextAlignmentOptions.Left,
            new Color(0.85f, 0.95f, 0.9f), wrap: false);
        RectTransform pRt = potionText.rectTransform;
        var pLe = potionText.gameObject.AddComponent<LayoutElement>();
        pLe.minHeight = 26f;
        pLe.preferredHeight = 30f;
        pLe.minWidth = 220f;
        potionText.text = "물약(X)";

        var potionTrack = CreateTrackRow(root.transform, "PotionTrack", 340f, 12f);
        var potionFillGo = new GameObject("PotionOverlay", typeof(RectTransform), typeof(Image));
        potionFillGo.transform.SetParent(potionTrack.transform, false);
        RectTransform poRt = potionFillGo.GetComponent<RectTransform>();
        poRt.anchorMin = new Vector2(0f, 0f);
        poRt.anchorMax = new Vector2(1f, 1f);
        poRt.offsetMin = Vector2.zero;
        poRt.offsetMax = Vector2.zero;
        potionOverlay = potionFillGo.GetComponent<Image>();
        potionOverlay.sprite = WhiteSprite();
        potionOverlay.color = new Color(0.3f, 0.3f, 0.34f, 0.76f);
        potionOverlay.type = Image.Type.Filled;
        potionOverlay.fillMethod = Image.FillMethod.Horizontal;
        potionOverlay.fillAmount = 0f;

        root.SetActive(false);
    }

    void BuildHiddenDashGauge()
    {
        Transform old = transform.Find("DashGaugeHidden");
        if (old != null)
            Destroy(old.gameObject);

        var host = new GameObject("DashGaugeHidden", typeof(RectTransform), typeof(Image));
        host.transform.SetParent(transform, false);
        host.SetActive(false);

        var track = CreateTrackRow(host.transform, "DashTrack", 340f, 12f);
        var dashFillGo = new GameObject("DashFill", typeof(RectTransform), typeof(Image));
        dashFillGo.transform.SetParent(track.transform, false);
        RectTransform dfRt = dashFillGo.GetComponent<RectTransform>();
        dfRt.anchorMin = new Vector2(0f, 0f);
        dfRt.anchorMax = new Vector2(1f, 1f);
        dfRt.offsetMin = Vector2.zero;
        dfRt.offsetMax = Vector2.zero;
        dashFill = dashFillGo.GetComponent<Image>();
        dashFill.sprite = WhiteSprite();
        dashFill.color = new Color(0.35f, 0.92f, 1f, 0.95f);
        dashFill.type = Image.Type.Filled;
        dashFill.fillMethod = Image.FillMethod.Horizontal;
        dashFill.fillAmount = 1f;
    }

    static void MkVerticalSpacer(Transform parent, float height)
    {
        var go = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }

    Image CreateLabeledGaugeBar(Transform parent, TMP_FontAsset font, string label, Color fillColor)
    {
        var row = new GameObject($"{label}Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);

        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.minHeight = 36f;
        rowLe.preferredHeight = 40f;

        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleLeft;
        h.spacing = 8f;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        h.padding = new RectOffset(0, 0, 2, 2);

        TMP_Text t = TmpBlock(row.transform, $"{label}Label", font, 24, FontStyles.Bold, TextAlignmentOptions.Left,
            Color.white, wrap: false);
        t.text = label;
        var labelLe = t.gameObject.AddComponent<LayoutElement>();
        labelLe.minWidth = 128f;
        labelLe.preferredWidth = 140f;

        var track = new GameObject($"{label}Track", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(row.transform, false);
        var trackImg = track.GetComponent<Image>();
        trackImg.sprite = WhiteSprite();
        trackImg.color = new Color(0.12f, 0.14f, 0.18f, 0.92f);
        var trackLe = track.AddComponent<LayoutElement>();
        trackLe.minWidth = 220f;
        trackLe.preferredWidth = 340f;
        trackLe.flexibleWidth = 1f;
        trackLe.minHeight = 10f;
        trackLe.preferredHeight = 10f;

        var fillGo = new GameObject($"{label}Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(track.transform, false);
        RectTransform fr = fillGo.GetComponent<RectTransform>();
        fr.anchorMin = new Vector2(0f, 0f);
        fr.anchorMax = new Vector2(1f, 1f);
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        Image fill = fillGo.GetComponent<Image>();
        fill.sprite = WhiteSprite();
        fill.color = fillColor;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 1f;

        return fill;
    }

    static GameObject CreateTrackRow(Transform parent, string name, float width, float height)
    {
        var trackGo = new GameObject(name, typeof(RectTransform), typeof(Image));
        trackGo.transform.SetParent(parent, false);
        RectTransform rt = trackGo.GetComponent<RectTransform>();
        Image img = trackGo.GetComponent<Image>();
        img.sprite = WhiteSprite();
        img.color = new Color(0.12f, 0.14f, 0.18f, 0.92f);

        var le = trackGo.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        le.minWidth = width * 0.5f;
        le.preferredWidth = width;
        le.flexibleWidth = 1f;

        return trackGo;
    }

    void BuildControlsPanel(TMP_FontAsset font)
    {
        Transform old = transform.Find("ControlsPanel");
        if (old != null)
            Destroy(old.gameObject);

        controlsPanel = new GameObject("ControlsPanel", typeof(RectTransform), typeof(Image));
        controlsPanel.transform.SetParent(transform, false);
        RectTransform rt = controlsPanel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(10f, -LeftHudTopInset);
        rt.sizeDelta = new Vector2(620f, 168f);

        Image bg = controlsPanel.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.03f, 0.05f, 0.09f, 0.86f);
        bg.raycastTarget = false;

        controlsPanelText = TmpBlock(controlsPanel.transform, "ControlsText", font, 26, FontStyles.Normal,
            TextAlignmentOptions.TopLeft, new Color(0.9f, 0.95f, 1f), wrap: true);
        RectTransform tr = controlsPanelText.rectTransform;
        tr.anchorMin = new Vector2(0f, 0f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.offsetMin = new Vector2(16f, 12f);
        tr.offsetMax = new Vector2(-16f, -12f);
        controlsPanelText.text = BuildControlsText();

        controlsPanel.SetActive(false);
    }

    void BuildStatsSkillPanel(TMP_FontAsset font)
    {
        Transform old = transform.Find("StatsSkillPanel");
        if (old != null)
            Destroy(old.gameObject);

        statsSkillPanel = new GameObject("StatsSkillPanel", typeof(RectTransform), typeof(Image));
        statsSkillPanel.transform.SetParent(transform, false);
        RectTransform rt = statsSkillPanel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(10f, -LeftHudTopInset);
        rt.sizeDelta = new Vector2(620f, 0f);

        Image bg = statsSkillPanel.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.03f, 0.05f, 0.09f, 0.86f);
        bg.raycastTarget = false;

        var panelLe = statsSkillPanel.AddComponent<LayoutElement>();
        panelLe.minWidth = 620f;
        panelLe.preferredWidth = 620f;

        var panelCsf = statsSkillPanel.AddComponent<ContentSizeFitter>();
        panelCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        panelCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vlg = statsSkillPanel.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.spacing = 12f;
        vlg.padding = new RectOffset(16, 16, 12, 12);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        statsPanelText = TmpBlock(statsSkillPanel.transform, "StatsText", font, 26, FontStyles.Bold,
            TextAlignmentOptions.TopLeft, new Color(0.55f, 0.92f, 1f), wrap: true);
        ConfigureTmpAutoHeight(statsPanelText, 150f);

        skillPanelText = TmpBlock(statsSkillPanel.transform, "SkillText", font, 24, FontStyles.Normal,
            TextAlignmentOptions.TopLeft, new Color(0.9f, 0.96f, 1f), wrap: true);
        ConfigureTmpAutoHeight(skillPanelText, 240f);

        statsSkillPanel.SetActive(false);
    }

    static void ConfigureTmpAutoHeight(TMP_Text text, float minHeight)
    {
        text.lineSpacing = 4f;
        text.overflowMode = TextOverflowModes.Overflow;
        text.textWrappingMode = TextWrappingModes.Normal;

        var le = text.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 560f;
        le.minHeight = minHeight;

        var csf = text.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    static string BuildControlsText()
    {
        return
            "플레이어 조작키\n" +
            "이동 ←/→   점프 Space   평타 A\n" +
            "대시 Shift   물약 X   일시정지 P\n" +
            "스킬 Q/W/E/R (레벨업으로 하나씩 해금 · F2에서 확인)   인벤토리 I";
    }

    static string BuildStatsText(PlayerController pc)
    {
        if (pc == null)
            return "현재 스탯\n연결 중…";

        return
            "현재 스탯\n" +
            $"체력 {pc.CurrentHealth}/{pc.maxHealth}\n" +
            $"스태미나 {pc.CurrentStamina:0}/{pc.MaxStamina:0}\n" +
            $"공격력 {pc.attackDamage}   공격속도+ {pc.AttackSpeedBonusPercent:0.#}%\n" +
            $"초당회복+ {pc.HpRegenPerSecond:0.#}   피해흡수+ {pc.FlatDamageAbsorb}\n" +
            $"피해감소+ {pc.IncomingDamageReductionBonusPercent:0.#}%";
    }

    /// <summary>HUD·스킬 테스트 패널 공통 스킬 단축키 안내.</summary>
    public static string BuildSkillListLines()
    {
        return
            "■ 조작\n" +
            "평타 A · 물약 X · 대시 Shift\n\n" +
            "■ 스킬 단축키\n" +
            "Q 교차 베기 · W 원거리 검기 · E 슬래시 대시 · R 검기난무";
    }

    static string BuildSkillPanelText(PlayerController pc)
    {
        if (pc == null)
            return "플레이어 연결 중…";

        var gates = pc.GetComponent<PlayerSkillUnlocks>();
        var sb = new StringBuilder(640);
        sb.AppendLine("플레이어 스킬");
        sb.AppendLine("획득 여부 · 등급/레벨 · 남은 쿨타임");
        sb.AppendLine();

        AppendSkillLine(sb, "Q", "교차 베기", gates != null && gates.crossSlashUnlocked, gates?.crossSlashTier ?? SkillTier.Common,
            gates?.crossSlashSkillLevel ?? 0, pc.GetComponent<PlayerCrossSlashSkill>()?.CooldownRemaining);
        AppendSkillLine(sb, "W", "검기", gates != null && gates.bladeBoltUnlocked, gates?.bladeBoltTier ?? SkillTier.Rare,
            gates?.bladeBoltSkillLevel ?? 0, pc.GetComponent<PlayerBladeBoltSkill>()?.CooldownRemaining);
        AppendSkillLine(sb, "E", "슬래시 대시", gates != null && gates.slashDashUnlocked, gates?.slashDashTier ?? SkillTier.Rare,
            gates?.slashDashSkillLevel ?? 0, pc.GetComponent<PlayerSlashDashSkill>()?.CooldownRemaining);

        var dual = pc.GetComponent<PlayerDualSkillsGH>();
        AppendSkillLine(sb, "R", "검기난무", gates != null && gates.bladeStormUnlocked, gates?.bladeStormTier ?? SkillTier.Legendary,
            gates?.bladeStormSkillLevel ?? 0, dual?.StormCooldownRemaining);

        return sb.ToString().TrimEnd();
    }

    static void AppendSkillLine(StringBuilder sb, string key, string name, bool unlocked, SkillTier tier, int level, float? cooldownRemaining)
    {
        if (!unlocked)
        {
            sb.AppendLine($"{key,-2} {name,-8} 미획득");
            return;
        }

        string cooldownText = cooldownRemaining.HasValue ? CoolText(cooldownRemaining.Value) : "컴포넌트 없음";
        sb.AppendLine($"{key,-2} {name,-8} 획득  {SkillTierUtil.ShortKo(tier)}·Lv{Mathf.Max(1, level)}  {cooldownText}");
    }

    static string CoolText(float remaining)
    {
        if (remaining <= 0.001f)
            return "READY";
        return $"{remaining:0.#}s";
    }

    void ConfigureSkillSandboxHud(TMP_FontAsset font)
    {
        if (topBarRootGo != null)
            topBarRootGo.SetActive(false);
        if (alwaysHudRt != null)
            alwaysHudRt.gameObject.SetActive(false);

        var wrap = new GameObject("SkillSandboxHudRoot", typeof(RectTransform));
        wrap.transform.SetParent(transform, false);
        skillSandboxHudRoot = wrap;
        RectTransform wrt = wrap.GetComponent<RectTransform>();
        wrt.anchorMin = new Vector2(0f, 1f);
        wrt.anchorMax = new Vector2(0f, 1f);
        wrt.pivot = new Vector2(0f, 1f);
        wrt.anchoredPosition = new Vector2(12f, -18f);
        wrt.sizeDelta = new Vector2(600f, 620f);

        var vlg = wrap.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.spacing = 10f;
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        TMP_Text hint = TmpBlock(wrap.transform, "SkillSandboxHint", font, 22, FontStyles.Normal, TextAlignmentOptions.TopLeft,
            new Color(0.85f, 0.92f, 1f), wrap: true);
        hint.text =
            "스킬 테스트 HUD · F2 끄기/켜기\n\n" +
            BuildSkillListLines() +
            "\n\n────────\n스태미나 · 남은 쿨 ↓";
        var hLe = hint.gameObject.AddComponent<LayoutElement>();
        hLe.minHeight = 260f;
        hLe.preferredHeight = 280f;

        if (staminaRowGameObject != null)
        {
            staminaRowGameObject.transform.SetParent(wrap.transform, false);
            if (staminaRowGameObject.GetComponent<LayoutElement>() == null)
            {
                var le = staminaRowGameObject.AddComponent<LayoutElement>();
                le.minHeight = 40f;
                le.preferredHeight = 44f;
            }
        }

        skillSandboxReadoutText = TmpBlock(wrap.transform, "SkillSandboxReadout", font, 22, FontStyles.Normal, TextAlignmentOptions.TopLeft,
            new Color(0.75f, 0.98f, 0.92f), wrap: true);
        skillSandboxReadoutText.gameObject.AddComponent<LayoutElement>().minHeight = 160f;

        wrap.SetActive(PlayerPrefs.GetInt(PrefKeySkillTestHudPanel, 1) == 1);
    }

    static string CoolLine(string label, float remaining)
    {
        if (remaining <= 0.001f)
            return $"{label} READY";
        return $"{label} {remaining:0.#}s";
    }

    static string BuildSkillSandboxReadout(PlayerController pc)
    {
        if (pc == null)
            return "";

        var sb = new StringBuilder(320);
        sb.AppendLine($"스태미나 {pc.CurrentStamina:0}/{pc.MaxStamina:0}");

        var cross = pc.GetComponent<PlayerCrossSlashSkill>();
        if (cross != null)
            sb.AppendLine(CoolLine("Q", cross.CooldownRemaining));

        var bolt = pc.GetComponent<PlayerBladeBoltSkill>();
        if (bolt != null)
            sb.AppendLine(CoolLine("W", bolt.CooldownRemaining));

        var slash = pc.GetComponent<PlayerSlashDashSkill>();
        if (slash != null)
            sb.AppendLine(CoolLine("E", slash.CooldownRemaining));

        var dual = pc.GetComponent<PlayerDualSkillsGH>();
        if (dual != null)
            sb.AppendLine(CoolLine("R", dual.StormCooldownRemaining));

        return sb.ToString().TrimEnd();
    }

    void ToggleAlwaysHud()
    {
        bool next = alwaysHudRt == null || !alwaysHudRt.gameObject.activeSelf;
        ApplyAlwaysHudVisible(next);
        PlayerPrefs.SetInt(PrefKeyAlwaysHud, next ? 1 : 0);
        PlayerPrefs.Save();
        RefreshLeftHudStack();
    }

    void ToggleStatsSkillPanel()
    {
        bool next = statsSkillPanel == null || !statsSkillPanel.activeSelf;
        ApplyStatsSkillPanelVisible(next);
        PlayerPrefs.SetInt(PrefKeyStatsSkill, next ? 1 : 0);
        PlayerPrefs.Save();
        RefreshLeftHudStack();
    }

    void ToggleControlsPanel()
    {
        bool next = controlsPanel == null || !controlsPanel.activeSelf;
        ApplyControlsPanelVisible(next);
        PlayerPrefs.SetInt(PrefKeyControls, next ? 1 : 0);
        PlayerPrefs.Save();
        RefreshLeftHudStack();
    }

    void ApplyAlwaysHudVisible(bool visible)
    {
        if (alwaysHudRt != null)
            alwaysHudRt.gameObject.SetActive(visible);
    }

    void ApplyControlsPanelVisible(bool visible)
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(visible);
    }

    void ApplyStatsSkillPanelVisible(bool visible)
    {
        if (statsSkillPanel != null)
            statsSkillPanel.SetActive(visible);
    }

    void RefreshLeftHudStack()
    {
        float y = LeftHudTopInset;

        if (alwaysHudRt != null && alwaysHudRt.gameObject.activeSelf)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(alwaysHudRt);
            float h = alwaysHudRt.rect.height;
            if (h < 80f)
                h = 168f;
            alwaysHudRt.anchoredPosition = new Vector2(8f, -y);
            y += h + 10f;
        }

        if (controlsPanel != null && controlsPanel.activeSelf)
        {
            RectTransform rt = controlsPanel.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(10f, -y);
            y += rt.sizeDelta.y + 10f;
        }

        if (statsSkillPanel != null && statsSkillPanel.activeSelf)
        {
            RebuildStatsSkillPanelLayout();
            RectTransform rt = statsSkillPanel.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(10f, -y);
            float h = rt.rect.height;
            if (h < 200f)
                h = 400f;
            y += h + 10f;
        }
    }

    void RebuildStatsSkillPanelLayout()
    {
        if (statsSkillPanel == null || !statsSkillPanel.activeSelf)
            return;

        if (statsPanelText != null)
            statsPanelText.ForceMeshUpdate();
        if (skillPanelText != null)
            skillPanelText.ForceMeshUpdate();

        RectTransform rt = statsSkillPanel.GetComponent<RectTransform>();
        if (rt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
    }

    static TextMeshProUGUI TmpBlock(Transform parent, string goName, TMP_FontAsset font, float size, FontStyles style,
        TextAlignmentOptions align, Color color, bool wrap)
    {
        var go = new GameObject(goName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.text = "";
        t.raycastTarget = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    static Sprite WhiteSprite()
    {
        if (s_whiteSprite != null)
            return s_whiteSprite;

        Texture2D tex = Texture2D.whiteTexture;
        s_whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect);
        return s_whiteSprite;
    }

    void TryEnsurePauseGrayOverlay()
    {
        PauseManager pm = FindAnyObjectByType<PauseManager>();
        if (pm == null)
            return;

        if (pm.grayOverlayUI != null)
            return;

        var go = new GameObject("GrayOverlay_Runtime", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.transform.SetAsFirstSibling();

        Image img = go.GetComponent<Image>();
        img.sprite = WhiteSprite();
        img.color = new Color(0.2f, 0.2f, 0.22f, 0.55f);
        img.raycastTarget = true;
        go.SetActive(false);

        pm.grayOverlayUI = go;
    }

    /// <summary>씬에 남은 루트 StageText/KillText(레거시 Canvas 잔여)를 끕니다.</summary>
    static void HideLegacySceneWaveKillTexts()
    {
        var all = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            TMP_Text t = all[i];
            if (t == null) continue;

            Transform tr = t.transform;
            if (tr.parent != null) continue;

            string n = tr.gameObject.name;
            if (n == "StageText" || n == "KillText")
                tr.gameObject.SetActive(false);
        }
    }

    void WireReferences(bool force)
    {
        if (force || wiredStage == null)
            wiredStage = FindAnyObjectByType<StageManager>();

        if (force || wiredPlayer == null || !wiredPlayer.gameObject.activeInHierarchy)
            wiredPlayer = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);

        if (wiredStage != null && waveText != null && killText != null)
        {
            wiredStage.stageText = waveText;
            wiredStage.killText = killText;
            wiredStage.RefreshWaveHudTexts();
        }

        HideLegacySceneWaveKillTexts();

        if (wiredPlayer != null)
        {
            wiredPlayer.hpSlider = null;
            wiredPlayer.staminaSlider = null;
            wiredPlayer.cooldownOverlay = potionOverlay;
            wiredPlayer.cooldownText = potionText;
            wiredPlayer.dashGaugeFill = dashFill;
        }
    }
}
