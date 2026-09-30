using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleSceneLoader : MonoBehaviour
{
    [Header("스테이지 선택 씬(비우면 바로 게임)")]
    public string stageSelectSceneName = "StageSelectScene";

    [Header("스테이지 선택 없이 바로 갈 게임 씬")]
    public string gameSceneName = "GameScene";

    Text hintText;
    float hintPulseStart;

    void Start()
    {
        BuildClickHint();
    }

    /// <summary>타이틀 화면에 클릭 안내가 전혀 없어 처음 보는 플레이어가 뭘 해야 할지 모르는 문제 보완(2026-09-30).</summary>
    void BuildClickHint()
    {
        var canvasGo = new GameObject("TitleClickHintCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var textGo = new GameObject("ClickHintText", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = (RectTransform)textGo.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(900f, 80f);
        rt.anchoredPosition = new Vector2(0f, 90f);

        hintText = textGo.AddComponent<Text>();
        hintText.font = HudFontResolver.GetLegacyFont();
        hintText.text = "클릭하여 시작";
        hintText.fontSize = 42;
        hintText.fontStyle = FontStyle.Bold;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.color = Color.white;

        hintPulseStart = Time.unscaledTime;
    }

    void LateUpdate()
    {
        if (hintText == null) return;
        float a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin((Time.unscaledTime - hintPulseStart) * 1.6f));
        Color c = hintText.color;
        hintText.color = new Color(c.r, c.g, c.b, a);
    }

    void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        RunSessionState.Clear();
        // 인벤토리·레벨 초기화 여부는 GameSceneRunBootstrap이 RunSessionState.PendingProgressReset을
        // 보고 단 한 곳에서 결정한다(죽음=초기화/클리어=유지, 2026-09-30) — 여기서 미리 비우지 않음.
        if (WaveBonusManager.Instance != null)
            WaveBonusManager.Instance.ForceAbortSelection();

        if (!string.IsNullOrWhiteSpace(stageSelectSceneName))
            SceneManager.LoadScene(stageSelectSceneName);
        else
            SceneManager.LoadScene(gameSceneName);
    }
}
