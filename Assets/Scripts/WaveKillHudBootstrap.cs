using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// 씬에 Canvas가 없을 때 웨이브·처치 수 TMP만 올려 <see cref="StageManager"/> 에 연결합니다.
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public class WaveKillHudBootstrap : MonoBehaviour
{
    [SerializeField] bool createEventSystemIfMissing = true;

    const string CanvasName = "Canvas_WaveKill";

    TMP_Text waveTmp;
    TMP_Text killTmp;

    void Awake()
    {
        if (FindAnyObjectByType<GameHudRoot>() != null)
            return;

        var existing = GameObject.Find(CanvasName);
        if (existing != null)
        {
            waveTmp = existing.transform.Find("WaveText")?.GetComponent<TMP_Text>();
            killTmp = existing.transform.Find("KillText")?.GetComponent<TMP_Text>();
            WireStageManager();
            return;
        }

        EnsureEventSystem();
        BuildCanvasAndTexts();
        WireStageManager();
    }

    void EnsureEventSystem()
    {
        if (!createEventSystemIfMissing) return;
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
    }

    void BuildCanvasAndTexts()
    {
        TMP_FontAsset font = HudFontResolver.GetFont();

        var canvasGo = new GameObject(CanvasName, typeof(RectTransform));
        Canvas cv = canvasGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 50;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
        canvasRt.anchorMin = Vector2.zero;
        canvasRt.anchorMax = Vector2.one;
        canvasRt.offsetMin = Vector2.zero;
        canvasRt.offsetMax = Vector2.zero;

        var barGo = new GameObject("TopBarBg", typeof(RectTransform));
        barGo.transform.SetParent(canvasGo.transform, false);
        Image barBg = barGo.AddComponent<Image>();
        barBg.sprite = WhiteSprite();
        barBg.color = new Color(0.02f, 0.04f, 0.08f, 0.75f);
        barBg.raycastTarget = false;
        RectTransform barRt = barGo.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0f, 1f);
        barRt.anchorMax = new Vector2(1f, 1f);
        barRt.pivot = new Vector2(0.5f, 1f);
        barRt.sizeDelta = new Vector2(0f, 118f);
        barRt.anchoredPosition = Vector2.zero;

        waveTmp = CreateTmp(canvasGo.transform, "WaveText", font, 38, FontStyles.Bold, TextAlignmentOptions.Center,
            new Color(0.5f, 0.94f, 1f));
        RectTransform waveRt = waveTmp.rectTransform;
        waveRt.anchorMin = new Vector2(0.28f, 1f);
        waveRt.anchorMax = new Vector2(0.72f, 1f);
        waveRt.pivot = new Vector2(0.5f, 1f);
        waveRt.anchoredPosition = new Vector2(0f, -8f);
        waveRt.sizeDelta = new Vector2(0f, 60f);

        killTmp = CreateTmp(canvasGo.transform, "KillText", font, 32, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
            Color.white);
        RectTransform killRt = killTmp.rectTransform;
        killRt.anchorMin = new Vector2(1f, 1f);
        killRt.anchorMax = new Vector2(1f, 1f);
        killRt.pivot = new Vector2(1f, 1f);
        killRt.anchoredPosition = new Vector2(-16f, -10f);
        killRt.sizeDelta = new Vector2(460f, 56f);
    }

    static TextMeshProUGUI CreateTmp(Transform parent, string name, TMP_FontAsset font, float size, FontStyles fs,
        TextAlignmentOptions align, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = fs;
        t.alignment = align;
        t.color = col;
        t.text = "";
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    static Sprite _white;

    static Sprite WhiteSprite()
    {
        if (_white != null) return _white;
        Texture2D tex = Texture2D.whiteTexture;
        _white = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect);
        return _white;
    }

    void WireStageManager()
    {
        if (waveTmp == null || killTmp == null) return;

        StageManager sm = GetComponent<StageManager>();
        if (sm == null) sm = FindAnyObjectByType<StageManager>();
        if (sm == null) return;

        sm.stageText = waveTmp;
        sm.killText = killTmp;
        sm.RefreshWaveHudTexts();
    }
}
