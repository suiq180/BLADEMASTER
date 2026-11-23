using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
    Transform settingsCanvasTf;

    void Start()
    {
        BuildClickHint();
        BuildSettingsButton();
        BuildCreditsButton();
        BuildVersionLabel();
    }

    /// <summary>보완목록 UI-9: 설정 버튼 아래 "크레딧" 버튼(Eder Muniz·KinoBloom MIT 등 필수 표기).</summary>
    void BuildCreditsButton()
    {
        var go = new GameObject("CreditsBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(settingsCanvasTf, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -92f);   // 설정 버튼(-24, 높이 56) 바로 아래
        rt.sizeDelta = new Vector2(160f, 56f);

        go.GetComponent<Image>().color = new Color(0.1f, 0.14f, 0.2f, 0.9f);
        go.GetComponent<Button>().onClick.AddListener(() =>
            CreditsPanelFactory.Build(settingsCanvasTf, HudFontResolver.GetFont(), null));
        go.AddComponent<ButtonHoverScale>();

        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var label = textGo.AddComponent<TextMeshProUGUI>();
        label.font = HudFontResolver.GetFont();
        label.text = "크레딧";
        label.fontSize = 24;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
    }

    /// <summary>보완목록 BD-7: 타이틀 우하단 버전 표기(Player Settings의 Version = Application.version).</summary>
    void BuildVersionLabel()
    {
        var go = new GameObject("VersionLabel", typeof(RectTransform));
        go.transform.SetParent(settingsCanvasTf, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-24f, 18f);
        rt.sizeDelta = new Vector2(300f, 36f);

        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = HudFontResolver.GetFont();
        label.text = "v" + Application.version;
        label.fontSize = 22;
        label.alignment = TextAlignmentOptions.BottomRight;
        label.color = new Color(1f, 1f, 1f, 0.55f);
        label.raycastTarget = false;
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
        canvasGo.AddComponent<GraphicRaycaster>();
        settingsCanvasTf = canvasGo.transform;

        var textGo = new GameObject("ClickHintText", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = (RectTransform)textGo.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        // 2026-11-11: 타이틀 이미지의 "START GAME" 글자(화면 아래 약 50~150px)와 겹쳐서 그 위 빈 공간으로 올림
        rt.sizeDelta = new Vector2(900f, 56f);
        rt.anchoredPosition = new Vector2(0f, 178f);

        hintText = textGo.AddComponent<Text>();
        hintText.font = HudFontResolver.GetLegacyFont();
        hintText.text = "클릭하여 시작";
        hintText.fontSize = 34;
        hintText.fontStyle = FontStyle.Bold;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.color = Color.white;

        hintPulseStart = Time.unscaledTime;
    }

    /// <summary>2026-10-14: 볼륨 조절할 방법이 게임 전체에 전혀 없던 것 보완 — 타이틀 우상단에 설정 버튼.</summary>
    void BuildSettingsButton()
    {
        var go = new GameObject("SettingsBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(settingsCanvasTf, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);
        rt.sizeDelta = new Vector2(160f, 56f);

        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.1f, 0.14f, 0.2f, 0.9f);

        Button btn = go.GetComponent<Button>();
        btn.onClick.AddListener(() => SettingsPanelFactory.Build(settingsCanvasTf, HudFontResolver.GetFont(), null));
        go.AddComponent<ButtonHoverScale>();

        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var label = textGo.AddComponent<TextMeshProUGUI>();
        label.font = HudFontResolver.GetFont();
        label.text = "설정";
        label.fontSize = 24;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
    }

    void LateUpdate()
    {
        if (hintText == null) return;
        float a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin((Time.unscaledTime - hintPulseStart) * 1.6f));
        Color c = hintText.color;
        hintText.color = new Color(c.r, c.g, c.b, a);
    }

    TMP_Text boothLabel;

    /// 부스 모드 표시(좌하단) — 켜져 있을 때만 보임. Ctrl+Shift+B로 전환(보완목록 BT-2).
    void RefreshBoothLabel()
    {
        if (boothLabel == null)
        {
            var go = new GameObject("BoothLabel", typeof(RectTransform));
            go.transform.SetParent(settingsCanvasTf, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(24f, 18f);
            rt.sizeDelta = new Vector2(500f, 36f);
            boothLabel = go.AddComponent<TextMeshProUGUI>();
            boothLabel.font = HudFontResolver.GetFont();
            boothLabel.fontSize = 22;
            boothLabel.alignment = TextAlignmentOptions.BottomLeft;
            boothLabel.color = new Color(1f, 0.8f, 0.3f, 0.8f);
            boothLabel.raycastTarget = false;
        }
        boothLabel.text = BoothMode.Enabled ? $"부스 모드 (스테이지 1 · 웨이브 {BoothMode.NormalWaves} + 보스)" : "";
    }

    void Update()
    {
        if (boothLabel == null && settingsCanvasTf != null) RefreshBoothLabel();
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKey(KeyCode.LeftShift) && Input.GetKeyDown(KeyCode.B))
        {
            BoothMode.Toggle();
            RefreshBoothLabel();
            return;
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        // 2026-10-14: 설정 버튼·패널을 추가하면서, 그 위를 클릭해도 "아무 데나 클릭하면 시작"이
        // 같이 발동해 설정 패널이 못 열리는 문제 방지.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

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
}
