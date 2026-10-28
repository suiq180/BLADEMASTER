using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 첫 실행 1웨이브 튜토리얼(GATE S-3, 2026-10-28). 공격하지 않는 더미 적 + 단계 안내:
/// 이동 → 평타(더미 1 처치) → 대시 → 레벨업 3택 → 남은 더미 처치. 각 단계를 해내야 다음 안내로 넘어간다.
/// StageManager가 1웨이브 시작 시 ShouldRun이면 생성하고, 웨이브 클리어 시 MarkDone으로 완료를 저장.
/// 씬 오브젝트라 재시작(씬 리로드) 시 같이 사라지고, 완료 전에 죽거나 나가면 다음 판에 다시 나온다.
/// </summary>
public class TutorialWaveController : MonoBehaviour
{
    public const string PrefKeyDone = "BM_TutorialDone";
    public const int DummyCount = 3;

    const float MoveDistanceGoal = 3f;
    const float StepCompleteHold = 0.9f;

    StageManager stageManager;
    PlayerController player;
    GameObject uiRoot;
    GameObject guideBox;
    Text stepText;
    Text bodyText;

    public static bool ShouldRun =>
        !SkillTestSession.FreezeWaveProgression && PlayerPrefs.GetInt(PrefKeyDone, 0) == 0;

    public static void MarkDone()
    {
        PlayerPrefs.SetInt(PrefKeyDone, 1);
        PlayerPrefs.Save();
    }

    public static TutorialWaveController Begin(StageManager owner)
    {
        var go = new GameObject("[TutorialWave]");
        var ctrl = go.AddComponent<TutorialWaveController>();
        ctrl.stageManager = owner;
        return ctrl;
    }

    void Start()
    {
        player = ResolvePlayer();
        BuildUi();
        StartCoroutine(CoRun());
    }

    PlayerController ResolvePlayer()
    {
        if (stageManager != null && stageManager.player != null &&
            stageManager.player.TryGetComponent(out PlayerController pc))
            return pc;
        return FindAnyObjectByType<PlayerController>();
    }

    IEnumerator CoRun()
    {
        // 1. 이동
        Show(1, "← → 방향키로 이동해 보세요");
        float lastX = player != null ? player.transform.position.x : 0f;
        float moved = 0f;
        while (moved < MoveDistanceGoal)
        {
            if (player != null)
            {
                float x = player.transform.position.x;
                moved += Mathf.Abs(x - lastX);
                lastX = x;
            }
            yield return null;
        }
        yield return CoStepDone();

        // 2. 평타
        Show(2, "<b>A</b> 키로 평타! 연습용 더미를 쓰러뜨리세요\n<size=24><color=#9FB3C8>더미는 공격하지 않아요</color></size>");
        stageManager.SpawnTutorialDummy();
        while (stageManager.CurrentKillCount < 1)
            yield return null;
        yield return CoStepDone();

        // 3. 대시
        Show(3, "<b>Shift</b> 키로 대시해 보세요\n<size=24><color=#9FB3C8>대시로 적의 공격을 피할 수 있어요</color></size>");
        while (player == null || !player.IsDashing)
            yield return null;
        yield return CoStepDone();

        // 4. 레벨업 3택 — 경험치를 채워 실제 레벨업 보상 패널을 띄운다(더미는 XP 0).
        Show(4, "레벨업! 보상 3개 중 하나를 고르세요\n<size=24><color=#9FB3C8>1·2·3 키 또는 클릭</color></size>");
        RunLevelState.AddXp(Mathf.Max(1, RunLevelState.XpToNext - RunLevelState.XpIntoLevel));
        float waitStart = Time.unscaledTime;
        while (!IsSelecting() && Time.unscaledTime - waitStart < 1f)
            yield return null;
        while (IsSelecting())
            yield return null;
        yield return CoStepDone();

        // 마무리 — 남은 더미 처치로 웨이브 클리어(클리어 시 StageManager가 MarkDone).
        int remaining = DummyCount - 1;
        Show(0, $"좋아요! 남은 더미 {remaining}마리를 쓰러뜨리세요");
        for (int i = 0; i < remaining; i++)
            stageManager.SpawnTutorialDummy(i * 1.6f);
        while (stageManager.CurrentKillCount < DummyCount)
            yield return null;

        Destroy(gameObject);
    }

    static bool IsSelecting() => WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting;

    IEnumerator CoStepDone()
    {
        if (bodyText != null)
            bodyText.text = "<color=#8DFFB0>완료!</color>";
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveClear();
        yield return new WaitForSeconds(StepCompleteHold);
    }

    void Show(int step, string body)
    {
        if (stepText != null)
            stepText.text = step > 0 ? $"튜토리얼  {step} / 4" : "튜토리얼";
        if (bodyText != null)
            bodyText.text = body;
    }

    void Update()
    {
        // 레벨업 3택 패널이 안내 박스와 겹치므로 선택 중엔 숨긴다(패널 자체에 조작 안내가 있음).
        if (guideBox != null)
            guideBox.SetActive(!IsSelecting());
    }

    void OnDestroy()
    {
        if (uiRoot != null)
            Destroy(uiRoot);
    }

    // ── UI (SkillUnlockToast와 같은 런타임 생성 방식) ─────────────────────
    void BuildUi()
    {
        uiRoot = new GameObject("TutorialGuide (Runtime)");
        var canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30500;
        var scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = HudFontResolver.GetLegacyFont();

        var box = NewChild(uiRoot.transform, "Box");
        box.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.86f);
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        // 상단 웨이브 HUD 바로 아래, 좌측 조작키 패널보다 위.
        box.sizeDelta = new Vector2(700f, 124f);
        box.anchoredPosition = new Vector2(0f, -162f);
        guideBox = box.gameObject;

        stepText = NewText(box, "Step", font, 24, new Color(1f, 0.82f, 0.48f, 1f), FontStyle.Bold);
        var stepRt = (RectTransform)stepText.transform;
        stepRt.anchorMin = new Vector2(0f, 1f);
        stepRt.anchorMax = new Vector2(1f, 1f);
        stepRt.pivot = new Vector2(0.5f, 1f);
        stepRt.sizeDelta = new Vector2(0f, 36f);
        stepRt.anchoredPosition = new Vector2(0f, -10f);

        bodyText = NewText(box, "Body", font, 32, Color.white, FontStyle.Bold);
        var bodyRt = (RectTransform)bodyText.transform;
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(20f, 10f);
        bodyRt.offsetMax = new Vector2(-20f, -44f);
    }

    static Text NewText(Transform parent, string name, Font font, int size, Color color, FontStyle style)
    {
        var t = NewChild(parent, name).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static RectTransform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
