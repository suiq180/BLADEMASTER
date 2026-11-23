using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// 보완목록 BT-1: 어트랙트 모드. 타이틀·스테이지 선택에서 30초 동안 입력이 없으면 스테이지 1 데모를 시작하고
/// <see cref="AttractBot"/>가 플레이어를 조종한다. 실제 키·마우스 입력이 들어오면 즉시 타이틀로(그 관람객이 바로 시작).
/// 데모는 75초 뒤 끝나고 타이틀로 → 다시 30초 무입력이면 반복. 데모 중 플레이어는 무적, 3택·인벤 교체는 자동,
/// 판 기록(BalanceRunLog)에는 남기지 않는다.
public class AttractMode : MonoBehaviour
{
    public const float IdleSecondsToStart = 30f;
    public const float DemoSeconds = 75f;
    const string TitleScene = "TitleScene", StageSelectScene = "StageSelectScene", GameScene = "GameScene";

    public static bool Active { get; private set; }

    const string PrefEnabled = "BM_AttractEnabled";

    /// 설정 메뉴 "데모 자동 재생" 켜기/끄기(PlayerPrefs, 기본 켜짐)
    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefEnabled, 1) != 0;
        set { PlayerPrefs.SetInt(PrefEnabled, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    static AttractMode instance;
    float lastInputAt, demoStartedAt;
    Vector3 lastMouse;
    Canvas overlay;
    TMP_Text hint, bigDemo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("[AttractMode]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AttractMode>();
        // 첫 씬의 sceneLoaded는 구독 전에 지나가므로 시작 씬이 타이틀이면 여기서 BGM을 기억
        if (SceneManager.GetActiveScene().name == TitleScene) RememberTitleBgm();
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        lastInputAt = Time.unscaledTime;
        if (s.name == TitleScene) RememberTitleBgm();
        if (Active && s.name == GameScene) BeginDemoInScene();
    }

    // ───────── 데모 BGM = 타이틀 BGM (사용자 요청 2026-11-11) ─────────
    // BGM은 각 씬에 놓인 AudioSource가 튼다(AudioManager 아님). 타이틀의 곡을 기억해 두었다가 데모 씬의 BGM 소스에 갈아 끼움.
    static AudioClip titleBgm;

    /// 씬의 BGM 소스 = 반복 재생하는 가장 긴 클립(20초 이상 — 효과음과 구분)
    static AudioSource FindBgmSource()
    {
        AudioSource best = null;
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.clip != null && a.loop && a.clip.length >= 20f && (best == null || a.clip.length > best.clip.length))
                best = a;
        return best;
    }

    static void RememberTitleBgm()
    {
        AudioSource src = FindBgmSource();
        if (src != null) titleBgm = src.clip;
    }

    static void UseTitleBgmInDemo()
    {
        if (titleBgm == null) return;
        AudioSource src = FindBgmSource();
        if (src == null || src.clip == titleBgm) return;
        src.clip = titleBgm;
        src.Play();
    }

    void Update()
    {
        bool anyInput = Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)
                        || (Input.mousePosition - lastMouse).sqrMagnitude > 16f;
        lastMouse = Input.mousePosition;

        if (Active)
        {
            float pulse = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.2f));
            if (hint != null) hint.alpha = 0.55f + 0.45f * pulse;
            if (bigDemo != null) bigDemo.alpha = 0.3f + 0.25f * pulse;   // 게임이 비쳐 보이게 반투명
            if (anyInput || Time.unscaledTime - demoStartedAt >= DemoSeconds) EndDemo();
            return;
        }

        if (anyInput) { lastInputAt = Time.unscaledTime; return; }

        string scene = SceneManager.GetActiveScene().name;
        // 진행 중인 런이 없을 때만(클리어 후 "타이틀로"·스테이지 선택에서 쉬는 중이면 데모가 그 런을 지워 버림)
        bool idleScene = (scene == TitleScene || scene == StageSelectScene) && RunSessionState.NextStageIndex == 0;
        if (Enabled && idleScene && Time.unscaledTime - lastInputAt >= IdleSecondsToStart)
            StartDemo();
    }

    void StartDemo()
    {
        if (titleBgm == null && SceneManager.GetActiveScene().name == TitleScene) RememberTitleBgm();
        Active = true;
        demoStartedAt = Time.unscaledTime;
        Time.timeScale = 1f;
        RunSessionState.Clear();
        RunSessionState.OnStageRunStarting();
        RunSessionState.SelectCampaignStage(0);   // 스테이지 1(무너진 성벽)
        SceneManager.LoadScene(GameScene);
    }

    void BeginDemoInScene()
    {
        PlayerController pc = PlayerController.Instance != null ? PlayerController.Instance : FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            UseTitleBgmInDemo();
            var bot = pc.GetComponent<AttractBot>() ?? pc.gameObject.AddComponent<AttractBot>();
            PlayerInputSource.Bot = bot;
        }
        ShowOverlay(true);
    }

    void EndDemo()
    {
        Active = false;
        PlayerInputSource.Bot = null;
        ShowOverlay(false);
        if (WaveBonusManager.Instance != null) WaveBonusManager.Instance.ForceAbortSelection();
        Time.timeScale = 1f;
        RunSessionState.MarkDied();   // 데모 런은 이어지지 않게
        lastInputAt = Time.unscaledTime;
        SceneManager.LoadScene(TitleScene);
    }

    void ShowOverlay(bool on)
    {
        if (on && overlay == null) BuildOverlay();
        if (overlay != null) overlay.gameObject.SetActive(on);
    }

    void BuildOverlay()
    {
        var go = new GameObject("AttractOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        overlay = go.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 200;   // 3택(100) 위
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 화면 아래 띠: "DEMO · 아무 키나 눌러 시작하세요"
        var band = new GameObject("Band", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(go.transform, false);
        var bandRt = band.GetComponent<RectTransform>();
        bandRt.anchorMin = new Vector2(0f, 0f);
        bandRt.anchorMax = new Vector2(1f, 0f);
        bandRt.pivot = new Vector2(0.5f, 0f);
        bandRt.anchoredPosition = new Vector2(0f, 12f);   // 화면 맨 아래(캐릭터가 서 있는 땅을 가리지 않게)
        bandRt.sizeDelta = new Vector2(0f, 72f);
        var img = band.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);
        img.raycastTarget = false;

        var t = new GameObject("Hint", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(band.transform, false);
        t.font = HudFontResolver.GetFont();
        t.fontSize = 40;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        t.text = "<color=#FF6060>DEMO</color>   ·   아무 키나 눌러 시작하세요";
        var tr = t.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        hint = t;

        // 화면 가운데 큰 "DEMO"(사용자 요청 2026-11-11: 데모인 게 더 잘 보이게)
        var big = new GameObject("BigDemo", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        big.transform.SetParent(go.transform, false);
        big.font = HudFontResolver.GetFont();
        big.fontSize = 220;
        big.fontStyle = FontStyles.Bold;
        big.characterSpacing = 18f;
        big.alignment = TextAlignmentOptions.Center;
        big.color = new Color(1f, 0.35f, 0.35f, 1f);
        big.outlineWidth = 0.18f;
        big.outlineColor = new Color(0f, 0f, 0f, 1f);
        big.raycastTarget = false;
        big.text = "DEMO";
        var br = big.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = new Vector2(0f, 90f);
        br.sizeDelta = new Vector2(1400f, 300f);
        bigDemo = big;
    }
}
