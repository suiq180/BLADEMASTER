using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 맵 테스트 진입(2026-11-23). StageTestEntry 씬에 붙인다.
/// 스테이지 선택의 순서 해금(1 → 2 → 3)을 건너뛰고 원하는 맵으로 바로 GameScene을 연다.
/// 스킬 테스트 씬과 달리 웨이브·레벨업·인벤토리가 실제 게임과 똑같이 돈다.
/// "기대 레벨로 시작"이면 기획서 §7.2 기대 레벨(맵 2 = 12, 맵 3 = 21)까지 한 레벨씩 올려
/// 그동안의 3택을 직접 고르거나(수동) 바로바로 무작위로 고르게(자동) 한다 — 앞 맵을 깨고 이어 온 상태를 흉내.
/// </summary>
public class StageTestEntry : MonoBehaviour
{
    [SerializeField] string gameSceneName = "GameScene";

    [Tooltip("맵 1·2·3을 시작할 때의 기대 레벨(전투밸런스 기획서 §7.2: 맵 1 끝 12, 맵 2 끝 약 21)")]
    [SerializeField] int[] expectedStartLevel = { 1, 12, 21 };

    static readonly string[] MapNames = { "맵 1", "맵 2", "맵 3" };

    int selectedMap = 1;
    int startLevel = 12;
    bool autoPick = true;

    GUIStyle panelStyle, titleStyle, labelStyle, buttonStyle, selectedStyle;

    void Awake()
    {
        Time.timeScale = 1f;
        startLevel = ExpectedLevel(selectedMap);
    }

    int ExpectedLevel(int map) =>
        expectedStartLevel != null && map < expectedStartLevel.Length ? Mathf.Max(1, expectedStartLevel[map]) : 1;

    void Update()
    {
        // 키보드로도: 1/2/3 맵, Enter 시작
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectMap(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectMap(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectMap(2);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartTest();
    }

    void SelectMap(int map)
    {
        selectedMap = map;
        startLevel = ExpectedLevel(map);
    }

    void EnsureStyles()
    {
        if (panelStyle != null) return;
        Texture2D bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.04f, 0.05f, 0.08f, 0.95f));
        bg.Apply();
        panelStyle = new GUIStyle(GUI.skin.box) { normal = { background = bg }, padding = new RectOffset(24, 24, 18, 18) };
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.55f, 0.95f, 1f) } };
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, normal = { textColor = Color.white } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        selectedStyle = new GUIStyle(buttonStyle) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.4f) } };
    }

    void OnGUI()
    {
        EnsureStyles();
        float s = Mathf.Max(1f, Screen.height / 1080f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        float w = 640f, h = 520f;
        float sw = Screen.width / s, sh = Screen.height / s;
        GUILayout.BeginArea(new Rect((sw - w) * 0.5f, (sh - h) * 0.5f, w, h), panelStyle);

        GUILayout.Label("맵 테스트", titleStyle);
        GUILayout.Label("스테이지 해금 순서를 건너뛰고 원하는 맵을 바로 시작합니다. 웨이브·레벨업·인벤토리는 실제 게임과 같아요.", labelStyle);
        GUILayout.Space(12f);

        GUILayout.Label("맵 (1 / 2 / 3 키)", labelStyle);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < MapNames.Length; i++)
            if (GUILayout.Button(i == selectedMap ? $"[{MapNames[i]}]" : MapNames[i], i == selectedMap ? selectedStyle : buttonStyle, GUILayout.Height(48f)))
                SelectMap(i);
        GUILayout.EndHorizontal();
        GUILayout.Space(10f);

        GUILayout.Label($"시작 레벨: {startLevel}   (이 맵 기대 레벨 {ExpectedLevel(selectedMap)})", labelStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-5", buttonStyle, GUILayout.Height(40f))) startLevel = Mathf.Max(1, startLevel - 5);
        if (GUILayout.Button("-1", buttonStyle, GUILayout.Height(40f))) startLevel = Mathf.Max(1, startLevel - 1);
        if (GUILayout.Button("+1", buttonStyle, GUILayout.Height(40f))) startLevel = Mathf.Min(40, startLevel + 1);
        if (GUILayout.Button("+5", buttonStyle, GUILayout.Height(40f))) startLevel = Mathf.Min(40, startLevel + 5);
        if (GUILayout.Button("레벨 1", buttonStyle, GUILayout.Height(40f))) startLevel = 1;
        GUILayout.EndHorizontal();
        GUILayout.Space(6f);

        if (startLevel > 1)
            autoPick = GUILayout.Toggle(autoPick,
                autoPick ? "  레벨업 보상 자동 선택(무작위, 바로 넘어감)" : "  레벨업 보상 직접 선택", buttonStyle, GUILayout.Height(40f));

        GUILayout.FlexibleSpace();
        if (GUILayout.Button($"{MapNames[selectedMap]} 시작 (Enter)", selectedStyle, GUILayout.Height(60f)))
            StartTest();

        GUILayout.EndArea();
        GUI.matrix = old;
    }

    void StartTest()
    {
        SkillTestSession.ClearSandbox();
        RunSessionState.EndTutorialRun();
        // 새 런으로 깨끗이 시작(레벨·인벤·늘린 칸·해금 초기화). GameScene 진입 때 부트스트랩이 레벨·인벤을 비운다.
        RunSessionState.BeginNewRun();
        // 레벨·인벤도 여기서 먼저 비운다. 부트스트랩도 비우지만 그건 sceneLoaded(플레이어 Awake 다음)라,
        // 지난 판 레벨이 남아 있으면 PlayerController.ApplyBalanceBase가 그 레벨로 최대 체력을 잡아 버린다.
        RunLevelState.Clear();
        RunInventoryState.Clear();
        RunSessionState.OnStageRunStarting();
        RunSessionState.SelectCampaignStage(selectedMap);
        AudioManager.EnsureExists();

        if (startLevel > 1)
            StageTestLevelBoost.Schedule(startLevel, autoPick);

        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }
}

/// <summary>
/// GameScene이 열리고 부트스트랩이 레벨을 초기화한 뒤, 목표 레벨까지 한 레벨씩 경험치를 넣는다.
/// 한 번에 여러 레벨을 넣으면 PlayerController의 레벨당 체력 +5가 한 번만 붙으므로 한 레벨씩.
/// 3택은 RunLevelController가 평소처럼 큐로 띄운다. 자동 선택이면 <see cref="AutoPickRewards"/>가 켜져
/// WaveBonusManager가 바로 무작위로 고르고, 인벤이 차면 교체도 마지막 칸으로 자동.
/// </summary>
public class StageTestLevelBoost : MonoBehaviour
{
    /// <summary>true인 동안 레벨업 3택·인벤 교체를 즉시 자동 처리(맵 테스트 시작 부스트 중에만).</summary>
    public static bool AutoPickRewards { get; private set; }

    int targetLevel;
    bool autoPick;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad() => AutoPickRewards = false;

    public static void Schedule(int level, bool auto)
    {
        var go = new GameObject("[StageTestLevelBoost]");
        DontDestroyOnLoad(go);
        var b = go.AddComponent<StageTestLevelBoost>();
        b.targetLevel = level;
        b.autoPick = auto;
    }

    void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        AutoPickRewards = false;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        StartCoroutine(Boost());
    }

    IEnumerator Boost()
    {
        // 부트스트랩(sceneLoaded)의 레벨 초기화와 플레이어 생성이 끝난 뒤
        yield return null;
        float waitUntil = Time.unscaledTime + 5f;
        while (FindAnyObjectByType<PlayerController>() == null && Time.unscaledTime < waitUntil)
            yield return null;

        AutoPickRewards = autoPick;
        while (RunLevelState.Level < targetLevel)
            RunLevelState.AddXp(Mathf.Max(1, RunLevelState.XpToNext - RunLevelState.XpIntoLevel));

        if (autoPick)
        {
            // 쌓인 3택이 다 소화될 때까지 기다렸다가 자동 선택을 끈다(이후 레벨업은 평소처럼 직접 선택).
            float giveUp = Time.unscaledTime + 60f;
            while (Time.unscaledTime < giveUp &&
                   (RunLevelState.PendingLevelUps > 0
                    || (WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting)
                    || (RunInventoryManager.Instance != null && RunInventoryManager.Instance.IsSwapModeActive)))
                yield return null;
        }

        Destroy(gameObject);
    }
}
