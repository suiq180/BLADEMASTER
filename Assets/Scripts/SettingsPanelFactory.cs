using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>설정 패널(볼륨 3개 + 데미지 숫자 + 해상도·화면 모드) — 타이틀·일시정지 메뉴에서 공용으로 재사용.
/// AudioManager.masterVolume/bgmVolume/sfxVolume을 직접 읽고 쓰며 PlayerPrefs로 영구 저장.</summary>
public static class SettingsPanelFactory
{
    static Sprite s_whiteSprite;

    public static GameObject Build(Transform parent, TMP_FontAsset font, System.Action onClose)
    {
        AudioManager.EnsureExists();
        AudioManager am = AudioManager.Instance;

        var root = new GameObject("SettingsPanel_Runtime", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dim = root.GetComponent<Image>();
        dim.sprite = WhiteSprite();
        dim.color = new Color(0f, 0f, 0f, 0.65f);
        dim.raycastTarget = true;

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(580f, 740f);
        Image panelBg = panel.GetComponent<Image>();
        panelBg.sprite = WhiteSprite();
        panelBg.color = new Color(0.08f, 0.1f, 0.15f, 0.97f);

        TmpLabel(panel.transform, font, "설정", 34, FontStyles.Bold, TextAlignmentOptions.Center,
            new Color(0.9f, 0.95f, 1f), new Vector2(0f, 320f), new Vector2(400f, 50f));

        float initMaster = am != null ? am.masterVolume : 1f;
        float initBgm = am != null ? am.bgmVolume : 0.75f;
        float initSfx = am != null ? am.sfxVolume : 1f;

        TMP_Text masterLabel = BuildVolumeRow(panel.transform, font, "마스터", initMaster, 210f,
            v => { if (am != null) am.SetMasterVolume(v); });
        TMP_Text bgmLabel = BuildVolumeRow(panel.transform, font, "배경음", initBgm, 140f,
            v => { if (am != null) am.SetBgmVolume(v); });
        TMP_Text sfxLabel = BuildVolumeRow(panel.transform, font, "효과음", initSfx, 70f,
            v => { if (am != null) am.SetSfxVolume(v); });

        BuildToggleRow(panel.transform, font, "데미지 숫자 표시", 5f,
            () => CombatFeedbackSettings.DamageNumbersEnabled,
            v => CombatFeedbackSettings.DamageNumbersEnabled = v);

        // 보완목록 BD-2: 해상도·화면 모드(빌드에서만 실제로 바뀜)
        BuildCycleRow(panel.transform, font, "해상도", -55f,
            () => DisplaySettings.ResolutionLabel, DisplaySettings.CycleResolution);
        BuildCycleRow(panel.transform, font, "화면 모드", -115f,
            () => DisplaySettings.ModeLabel, DisplaySettings.ToggleWindowed);

        // 보완목록 BT-1: 타이틀·스테이지 선택에서 30초 무입력 시 데모(어트랙트 모드)
        BuildToggleRow(panel.transform, font, "데모 자동 재생", -175f,
            () => AttractMode.Enabled,
            v => AttractMode.Enabled = v);

        // 저스트회피 기획서 §6.1: 판정 시간만 넓히는 설정(보통 0.10초 / 넉넉 0.15초). 부스 모드에선 늘 넉넉.
        BuildCycleRow(panel.transform, font, "저스트 회피 판정", -235f,
            () => BoothMode.Enabled ? "넉넉 (부스)" : JustDodgeSettings.ModeLabel,
            () => JustDodgeSettings.EasyPreference = !JustDodgeSettings.EasyPreference);

        var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        closeGo.transform.SetParent(panel.transform, false);
        RectTransform closeRt = closeGo.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.5f, 0.5f);
        closeRt.anchorMax = new Vector2(0.5f, 0.5f);
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(0f, -310f);
        closeRt.sizeDelta = new Vector2(200f, 56f);
        Image closeBg = closeGo.GetComponent<Image>();
        closeBg.sprite = WhiteSprite();
        closeBg.color = new Color(0.1f, 0.14f, 0.2f, 1f);
        closeGo.AddComponent<ButtonHoverScale>();
        Button closeBtn = closeGo.GetComponent<Button>();
        closeBtn.onClick.AddListener(() =>
        {
            if (onClose != null) onClose();
            Object.Destroy(root);
        });
        TmpLabel(closeGo.transform, font, "닫기", 24, FontStyles.Bold, TextAlignmentOptions.Center,
            Color.white, Vector2.zero, new Vector2(200f, 56f));

        return root;
    }

    static TMP_Text BuildVolumeRow(Transform parent, TMP_FontAsset font, string label, float initValue, float yOffset,
        System.Action<float> onChanged)
    {
        // 2026-11-11: 글자 칸이 패널(폭 580) 왼쪽 밖으로 나가던 것 → 슬라이더 왼쪽 끝(-200)에 맞춰 패널 안쪽에서 시작
        TMP_Text valueLabel = TmpLabel(parent, font, $"{label} {Mathf.RoundToInt(initValue * 100f)}%", 22, FontStyles.Normal,
            TextAlignmentOptions.Left, Color.white, new Vector2(-100f, yOffset + 26f), new Vector2(200f, 32f));

        Slider slider = MakeSlider(parent, new Vector2(20f, yOffset), new Vector2(440f, 24f));
        slider.value = initValue;
        slider.onValueChanged.AddListener(v =>
        {
            valueLabel.text = $"{label} {Mathf.RoundToInt(v * 100f)}%";
            onChanged(v);
        });

        return valueLabel;
    }

    /// 켜짐/꺼짐 버튼 한 줄. 누를 때마다 값을 뒤집고 즉시 저장.
    static void BuildToggleRow(Transform parent, TMP_FontAsset font, string label, float yOffset,
        System.Func<bool> get, System.Action<bool> set)
    {
        TmpLabel(parent, font, label, 22, FontStyles.Normal, TextAlignmentOptions.Left, Color.white,
            new Vector2(-130f, yOffset), new Vector2(300f, 32f));

        var go = new GameObject("Toggle", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(175f, yOffset);
        rt.sizeDelta = new Vector2(120f, 40f);
        Image bg = go.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        TMP_Text state = TmpLabel(go.transform, font, "", 20, FontStyles.Bold, TextAlignmentOptions.Center,
            Color.white, Vector2.zero, new Vector2(120f, 40f));

        void Refresh()
        {
            bool on = get();
            state.text = on ? "켜짐" : "꺼짐";
            bg.color = on ? new Color(0.2f, 0.55f, 0.85f, 1f) : new Color(0.25f, 0.27f, 0.32f, 1f);
        }

        go.GetComponent<Button>().onClick.AddListener(() => { set(!get()); Refresh(); });
        go.AddComponent<ButtonHoverScale>();
        Refresh();
    }

    /// 값 하나를 보여 주고 누를 때마다 다음 값으로 넘기는 버튼 한 줄(해상도·화면 모드).
    static void BuildCycleRow(Transform parent, TMP_FontAsset font, string label, float yOffset,
        System.Func<string> get, System.Action next)
    {
        TmpLabel(parent, font, label, 22, FontStyles.Normal, TextAlignmentOptions.Left, Color.white,
            new Vector2(-130f, yOffset), new Vector2(300f, 32f));

        var go = new GameObject("Cycle", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(150f, yOffset);
        rt.sizeDelta = new Vector2(170f, 40f);
        Image bg = go.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.2f, 0.55f, 0.85f, 1f);
        TMP_Text value = TmpLabel(go.transform, font, get(), 20, FontStyles.Bold, TextAlignmentOptions.Center,
            Color.white, Vector2.zero, new Vector2(170f, 40f));

        go.GetComponent<Button>().onClick.AddListener(() => { next(); value.text = get(); });
        go.AddComponent<ButtonHoverScale>();
    }

    static Slider MakeSlider(Transform parent, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        Stretch(bg.GetComponent<RectTransform>());
        Image bgImg = bg.GetComponent<Image>();
        bgImg.sprite = WhiteSprite();
        bgImg.color = new Color(0.2f, 0.22f, 0.28f, 1f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        Stretch(fillArea.GetComponent<RectTransform>());

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        Stretch(fill.GetComponent<RectTransform>());
        Image fillImg = fill.GetComponent<Image>();
        fillImg.sprite = WhiteSprite();
        fillImg.color = new Color(0.45f, 0.78f, 1f, 1f);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        Stretch(handleArea.GetComponent<RectTransform>());

        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform handleRt = handle.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(20f, size.y + 10f);
        Image handleImg = handle.GetComponent<Image>();
        handleImg.sprite = WhiteSprite();
        handleImg.color = Color.white;

        Slider slider = go.GetComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handleRt;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;

        return slider;
    }

    static TMP_Text TmpLabel(Transform parent, TMP_FontAsset font, string text, float size, FontStyles style,
        TextAlignmentOptions align, Color color, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.text = text;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite WhiteSprite()
    {
        if (s_whiteSprite != null) return s_whiteSprite;
        Texture2D tex = Texture2D.whiteTexture;
        s_whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect);
        return s_whiteSprite;
    }
}
