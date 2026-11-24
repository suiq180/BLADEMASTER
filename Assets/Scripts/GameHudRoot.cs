using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    // 2026-11-24: 플레이어 체력바를 Pixel Health Pack(unbreaded, CC0) 픽셀 그림으로 교체.
    // 둥근 끝이 늘어나지 않게 빨간 채움은 늘이지 않고 RectMask2D 오른쪽 여백으로 잘라 체력 비율을 표시.
    RectMask2D hpFillMask;
    // 저스트 회피(기획서 §2.4·§6.1): 성공하면 스태미나 바가 0.2초 하늘색으로 반짝, 넉넉 판정이면 옆에 "판정 넉넉".
    TMP_Text justEasyTag;
    Color staminaBaseColor;
    float staminaFlashUntil = -1f;
    const float StaminaFlashSeconds = 0.2f;
    static readonly Color StaminaFlashColor = new Color(0.55f, 0.9f, 1f);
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

    TMP_Text finalClearText;
    GameObject finalClearPanelRoot;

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

    void OnEnable() => PlayerController.JustDodged += OnJustDodged;
    void OnDisable() => PlayerController.JustDodged -= OnJustDodged;
    void OnJustDodged() => staminaFlashUntil = Time.unscaledTime + StaminaFlashSeconds;

    void LateUpdate()
    {
        if (wiredPlayer != null)
        {
            float hpFrac = Mathf.Clamp01(wiredPlayer.CurrentHealth / Mathf.Max(1f, wiredPlayer.maxHealth));
            if (hpFillMask != null)
            {
                float cut = hpFillMask.rectTransform.rect.width * (1f - hpFrac);
                if (!Mathf.Approximately(hpFillMask.padding.z, cut))
                    hpFillMask.padding = new Vector4(0f, 0f, cut, 0f);
            }
            else if (hpFill != null)
                hpFill.fillAmount = hpFrac;
            if (staminaFill != null)
            {
                staminaFill.fillAmount = Mathf.Clamp01(wiredPlayer.CurrentStamina / Mathf.Max(1f, wiredPlayer.MaxStamina));
                float k = staminaFlashUntil > 0f ? Mathf.Clamp01((staminaFlashUntil - Time.unscaledTime) / StaminaFlashSeconds) : 0f;
                staminaFill.color = Color.Lerp(staminaBaseColor, StaminaFlashColor, k);
            }
            if (justEasyTag != null && justEasyTag.gameObject.activeSelf != JustDodgeSettings.IsEasy)
                justEasyTag.gameObject.SetActive(JustDodgeSettings.IsEasy);
            // UI 최적화(2026-11-11): F2 패널은 매 프레임 글자·레이아웃을 강제 재계산하던 것 → 0.1초마다, 글자가 바뀔 때만
            bool panelTick = Time.unscaledTime >= nextPanelRefresh;
            if (panelTick) nextPanelRefresh = Time.unscaledTime + PanelRefreshInterval;
            if (panelTick && statsSkillPanel != null && statsSkillPanel.activeSelf)
            {
                bool changed = false;
                changed |= SetIfChanged(statsPanelText, BuildStatsText(wiredPlayer));
                changed |= SetIfChanged(skillPanelText, BuildSkillPanelText(wiredPlayer));
                if (changed) RebuildStatsSkillPanelLayout();
            }
            if (panelTick && skillSandboxReadoutText != null && skillSandboxHudRoot != null && skillSandboxHudRoot.activeSelf)
                SetIfChanged(skillSandboxReadoutText, BuildSkillSandboxReadout(wiredPlayer));
        }
        else if (SkillTestSession.FreezeWaveProgression && skillSandboxReadoutText != null && skillSandboxHudRoot != null &&
                 skillSandboxHudRoot.activeSelf)
        {
            skillSandboxReadoutText.text = "플레이어 연결 중…";
        }

        // 레벨/경험치는 RunLevelState(정적) 직접 참조 — 플레이어 연결과 무관하게 갱신.
        if (xpFill != null)
            xpFill.fillAmount = RunLevelState.Progress01;
        if (levelText != null && shownLevel != RunLevelState.Level)
        {
            shownLevel = RunLevelState.Level;
            levelText.text = $"Lv.{shownLevel}";   // 레벨이 바뀔 때만(매 프레임 문자열 생성 방지)
        }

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
        BuildEndScreens(font);
    }

    /// <summary>최종 클리어 화면. 2026-10-14: 기존엔 어두운 배경 위에 "Clear!!" 텍스트 한 줄뿐이라
    /// (게다가 부모 루트가 비활성 상태로 생성된 뒤 자식 텍스트만 활성화돼 실제로는 전혀 보이지
    /// 않던 잠복 버그도 있었음) 완성도 보완 차원에서 제목·전적 요약·버튼이 있는 패널로 교체.
    /// 게임오버 쪽은 이관 불필요 — PlayerController.Die()가 gameOverManager==null이면
    /// 이미 자체 폴백(GameOverScreen.Show())을 타므로 씬 오브젝트 자체가 필요 없음.
    /// 맨 마지막에 생성해 다른 HUD 요소보다 위에 그려지게 함(형제 순서 = 렌더 순서).</summary>
    void BuildEndScreens(TMP_FontAsset font)
    {
        var clearGo = new GameObject("FinalClearScreen", typeof(RectTransform), typeof(Image));
        clearGo.transform.SetParent(transform, false);
        StretchFull(clearGo.GetComponent<RectTransform>());
        Image clearBg = clearGo.GetComponent<Image>();
        clearBg.sprite = WhiteSprite();
        clearBg.color = new Color(0.02f, 0.03f, 0.06f, 0.88f);
        clearBg.raycastTarget = true;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(clearGo.transform, false);
        RectTransform panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(640f, 420f);
        Image panelBg = panelGo.GetComponent<Image>();
        panelBg.sprite = WhiteSprite();
        panelBg.color = new Color(0.08f, 0.1f, 0.15f, 0.97f);

        TextMeshProUGUI title = TmpBlock(panelGo.transform, "Title", font, 52, FontStyles.Bold,
            TextAlignmentOptions.Center, new Color(0.65f, 0.95f, 1f), wrap: true);
        title.text = "스테이지 클리어!";
        RectTransform titleRt = title.rectTransform;
        titleRt.anchorMin = new Vector2(0.06f, 0.5f);
        titleRt.anchorMax = new Vector2(0.94f, 0.5f);
        titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, 130f);
        titleRt.sizeDelta = new Vector2(0f, 80f);

        finalClearText = TmpBlock(panelGo.transform, "FinalClearText", font, 26, FontStyles.Normal,
            TextAlignmentOptions.Center, new Color(0.85f, 0.88f, 0.92f), wrap: true);
        RectTransform fcRt = finalClearText.rectTransform;
        fcRt.anchorMin = new Vector2(0.06f, 0.5f);
        fcRt.anchorMax = new Vector2(0.94f, 0.5f);
        fcRt.pivot = new Vector2(0.5f, 0.5f);
        fcRt.anchoredPosition = new Vector2(0f, 20f);
        fcRt.sizeDelta = new Vector2(0f, 100f);

        // 전투밸런스 §7.1: "다음 스테이지로"(기본) + "타이틀로"(런 유지). 마지막 스테이지면 런 완료 화면으로 바뀜(FinalClearScreen.Configure).
        GameObject nextBtn = MakeMenuButton(panelGo.transform, font, "다음 스테이지로", -100f, () =>
        {
            RunSessionState.SelectCampaignStage(RunSessionState.NextStageIndex);
            SceneManager.LoadScene("GameScene");
        });
        GameObject titleBtn = MakeMenuButton(panelGo.transform, font, "타이틀로", -172f, () => SceneManager.LoadScene("TitleScene"));

        var screen = clearGo.AddComponent<FinalClearScreen>();
        screen.title = title;
        screen.stats = finalClearText;
        screen.panel = panelRt;
        screen.nextButton = nextBtn;
        screen.titleButton = titleBtn;

        clearGo.SetActive(false);
        finalClearPanelRoot = clearGo;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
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
            ? "ESC 일시정지 · F1 게이지 · F2 스탯/스킬 · F3 조작키 · F5 스탯치트 · F6 몬스터소환 · F7 스킬등급 · F9 보스(테스트)"
            : "ESC 일시정지 · F1 게이지 · F2 스탯/스킬 · F3 조작키 · I 인벤토리";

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
        ApplyPixelHealthBarSkin(hpFill);
        staminaFill = CreateLabeledGaugeBar(root.transform, font, "스태미나", new Color(0.35f, 0.92f, 0.46f));
        staminaRowGameObject = staminaFill.transform.parent.parent.gameObject;
        staminaBaseColor = staminaFill.color;
        justEasyTag = TmpBlock(staminaRowGameObject.transform, "JustEasyTag", font, 16, FontStyles.Normal,
            TextAlignmentOptions.Left, new Color(0.62f, 0.66f, 0.72f), wrap: false);
        justEasyTag.text = "판정 넉넉";
        var easyLe = justEasyTag.gameObject.AddComponent<LayoutElement>();
        easyLe.minWidth = 70f;
        easyLe.preferredWidth = 76f;
        justEasyTag.gameObject.SetActive(JustDodgeSettings.IsEasy);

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

    const string PixelHpEmptyPath = "BM/PixelHealth/hp_bar_empty";   // 88x24, 검은 테두리 4px + 회색 속
    const string PixelHpFillPath = "BM/PixelHealth/hp_bar_fill";     // 80x16, 빨간 채움(테두리 안쪽에 딱 맞음)
    const float PixelHpBorder = 4f;                                  // 테두리 두께(스프라이트 1px = UI 1)

    /// 기본 막대(CreateLabeledGaugeBar)를 픽셀 체력바로 바꾼다: 트랙 = 빈 바(9-slice), 채움 = 빨간 바(9-slice)를
    /// 테두리 안쪽 영역(RectMask2D)에 꽉 채우고, 체력 비율만큼 마스크 오른쪽을 잘라 보여 준다(Update).
    /// 스프라이트가 없으면 기존 막대를 그대로 둔다.
    void ApplyPixelHealthBarSkin(Image fill)
    {
        Sprite empty = Resources.Load<Sprite>(PixelHpEmptyPath);
        Sprite fillSprite = Resources.Load<Sprite>(PixelHpFillPath);
        if (fill == null || empty == null || fillSprite == null) return;

        RectTransform track = (RectTransform)fill.transform.parent;
        Image trackImg = track.GetComponent<Image>();
        trackImg.sprite = empty;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = Color.white;
        var trackLe = track.GetComponent<LayoutElement>();
        trackLe.minHeight = 24f;
        trackLe.preferredHeight = 24f;

        var areaGo = new GameObject("체력FillArea", typeof(RectTransform), typeof(RectMask2D));
        areaGo.transform.SetParent(track, false);
        RectTransform area = (RectTransform)areaGo.transform;
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(PixelHpBorder, PixelHpBorder);
        area.offsetMax = new Vector2(-PixelHpBorder, -PixelHpBorder);
        hpFillMask = areaGo.GetComponent<RectMask2D>();

        fill.transform.SetParent(area, false);
        RectTransform fr = fill.rectTransform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        fill.sprite = fillSprite;
        fill.type = Image.Type.Sliced;
        fill.color = Color.white;
        fill.fillAmount = 1f;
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
            "대시 Shift   물약 X   일시정지 ESC\n" +
            "저스트 회피: 맞기 직전 Shift (피해 0 · 스태미나 회복 · 바로 다시 대시)\n" +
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
            $"공격력 {pc.AttackPower}   공격속도+ {pc.AttackSpeedBonusPercent:0.#}%\n" +
            $"치명 {pc.CritChance * 100f:0.#}% · {pc.CritDamage * 100f:0}%   관통 {pc.DefensePenetration * 100f:0}%\n" +
            $"초당회복+ {pc.HpRegenPerSecond:0.#}   피해흡수+ {pc.FlatDamageAbsorb}\n" +
            $"피해감소+ {pc.IncomingDamageReductionBonusPercent:0.#}%";
    }

    /// <summary>HUD·스킬 테스트 패널 공통 스킬 단축키 안내.</summary>
    public static string BuildSkillListLines()
    {
        return
            "■ 조작\n" +
            "평타 A · 물약 X · 대시 Shift\n" +
            "저스트 회피: 맞기 직전 Shift\n\n" +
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
        AppendSkillLine(sb, "W", "검기", gates != null && gates.bladeBoltUnlocked, gates?.bladeBoltTier ?? SkillTier.Common,
            gates?.bladeBoltSkillLevel ?? 0, pc.GetComponent<PlayerBladeBoltSkill>()?.CooldownRemaining);
        AppendSkillLine(sb, "E", "슬래시 대시", gates != null && gates.slashDashUnlocked, gates?.slashDashTier ?? SkillTier.Common,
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

    const float PanelRefreshInterval = 0.1f;
    float nextPanelRefresh;
    int shownLevel = -1;

    /// 글자가 실제로 바뀔 때만 대입(같은 문자열 대입도 비교 비용은 들지만 레이아웃 강제 재계산은 피함). 바뀌었으면 true.
    static bool SetIfChanged(TMP_Text t, string s)
    {
        if (t == null || t.text == s) return false;
        t.text = s;
        return true;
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

        if (pm.grayOverlayUI == null)
        {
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

        if (pm.pauseMenuUI == null)
            pm.pauseMenuUI = BuildPauseMenu(pm, HudFontResolver.GetFont());
    }

    /// <summary>2026-10-14: 일시정지 때 재개/재시작/타이틀로 버튼이 아예 없던 것(그냥 멈추고 어두워지기만
    /// 함) — 화면 맨 위(다른 HUD보다 나중에 생성돼 가장 위에 그려짐)에 중앙 정렬 버튼 3개 추가.</summary>
    GameObject BuildPauseMenu(PauseManager pm, TMP_FontAsset font)
    {
        var root = new GameObject("PauseMenu_Runtime", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var title = TmpBlock(root.transform, "PauseTitle", font, 44, FontStyles.Bold,
            TextAlignmentOptions.Center, new Color(0.9f, 0.95f, 1f), wrap: false);
        title.text = "일시정지";
        RectTransform titleRt = title.rectTransform;
        titleRt.anchorMin = new Vector2(0.5f, 0.5f);
        titleRt.anchorMax = new Vector2(0.5f, 0.5f);
        titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, 155f);
        titleRt.sizeDelta = new Vector2(500f, 60f);

        // 보완목록 UI-10: 지금 런 정보(스테이지·웨이브·레벨·플레이 시간) — 메뉴가 열릴 때마다 갱신
        var info = TmpBlock(root.transform, "PauseRunInfo", font, 24, FontStyles.Normal,
            TextAlignmentOptions.Center, new Color(0.75f, 0.82f, 0.92f), wrap: false);
        RectTransform infoRt = info.rectTransform;
        infoRt.anchorMin = infoRt.anchorMax = new Vector2(0.5f, 0.5f);
        infoRt.pivot = new Vector2(0.5f, 0.5f);
        infoRt.anchoredPosition = new Vector2(0f, 102f);
        infoRt.sizeDelta = new Vector2(900f, 36f);
        root.AddComponent<PauseRunInfo>().label = info;

        Transform canvasTf = transform;
        MakeMenuButton(root.transform, font, "재개", 50f, pm.Resume);
        MakeMenuButton(root.transform, font, "설정", -20f, () => SettingsPanelFactory.Build(canvasTf, font, null));
        MakeMenuButton(root.transform, font, "조작법", -90f, ToggleControlsPanel);   // F3 패널과 같음
        MakeMenuButton(root.transform, font, "재시작", -160f, pm.RestartStage);
        MakeMenuButton(root.transform, font, "타이틀로", -230f, pm.QuitToTitle);
        if (RunSessionState.TutorialRun)
            MakeMenuButton(root.transform, font, "튜토리얼 건너뛰기", -300f, pm.SkipTutorial);

        root.SetActive(false);
        return root;
    }

    static GameObject MakeMenuButton(Transform parent, TMP_FontAsset font, string label, float yOffset, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject($"PauseBtn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, yOffset);
        rt.sizeDelta = new Vector2(280f, 64f);

        Image bg = go.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.1f, 0.14f, 0.2f, 0.95f);

        Button btn = go.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 1f);
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.2f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
        go.AddComponent<ButtonHoverScale>();

        var text = TmpBlock(go.transform, "Label", font, 28, FontStyles.Bold,
            TextAlignmentOptions.Center, Color.white, wrap: false);
        text.text = label;
        text.raycastTarget = false;
        RectTransform textRt = text.rectTransform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
        return go;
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

        if (wiredStage != null && finalClearText != null)
            wiredStage.finalClearText = finalClearText;
        if (wiredStage != null && finalClearPanelRoot != null)
            wiredStage.finalClearPanelRoot = finalClearPanelRoot;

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
