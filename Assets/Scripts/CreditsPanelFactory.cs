using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>크레딧 패널(보완목록 UI-9) — 타이틀의 "크레딧" 버튼에서 연다.
/// 문구는 Resources/BM/BM_Credits.txt에서 읽는다("## 제목", "# 주석"). 에셋이 바뀌면 그 파일만 고치면 됨.
/// 천천히 자동 스크롤, 휠·드래그로 직접 넘기면 잠시 멈춤, ESC 또는 닫기 버튼으로 닫힘.</summary>
public static class CreditsPanelFactory
{
    const string CreditsResource = "BM/BM_Credits";
    static Sprite s_whiteSprite;

    public static GameObject Build(Transform parent, TMP_FontAsset font, System.Action onClose)
    {
        var root = new GameObject("CreditsPanel_Runtime", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        Stretch(root.GetComponent<RectTransform>());
        Image dim = root.GetComponent<Image>();
        dim.sprite = WhiteSprite();
        dim.color = new Color(0f, 0f, 0f, 0.8f);
        dim.raycastTarget = true;   // 뒤의 "클릭하여 시작"으로 클릭이 새지 않게

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(1100f, 900f);
        Image panelBg = panel.GetComponent<Image>();
        panelBg.sprite = WhiteSprite();
        panelBg.color = new Color(0.08f, 0.1f, 0.15f, 0.97f);

        Label(panel.transform, font, "크레딧", 38, FontStyles.Bold, new Color(0.9f, 0.95f, 1f),
            new Vector2(0f, 400f), new Vector2(600f, 60f));

        // 스크롤 영역
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport.transform.SetParent(panel.transform, false);
        RectTransform vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = vpRt.anchorMax = new Vector2(0.5f, 0.5f);
        vpRt.pivot = new Vector2(0.5f, 0.5f);
        vpRt.anchoredPosition = new Vector2(0f, 10f);
        vpRt.sizeDelta = new Vector2(1000f, 700f);
        Image vpImg = viewport.GetComponent<Image>();
        vpImg.sprite = WhiteSprite();
        vpImg.color = new Color(0f, 0f, 0f, 0.001f);   // 휠·드래그를 받기 위한 거의 투명한 판

        var content = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = Vector2.zero;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var text = content.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 24;
        text.color = new Color(0.86f, 0.9f, 0.96f);
        text.alignment = TextAlignmentOptions.Top;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.margin = new Vector4(20f, 0f, 20f, 0f);
        text.text = BuildCreditsText();

        var scroll = viewport.AddComponent<ScrollRect>();
        scroll.viewport = vpRt;
        scroll.content = contentRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.inertia = true;

        void Close()
        {
            onClose?.Invoke();
            Object.Destroy(root);
        }

        var auto = root.AddComponent<CreditsAutoScroll>();
        auto.Init(scroll, Close);

        BuildCloseButton(panel.transform, font, Close);
        return root;
    }

    /// BM_Credits.txt → TMP 서식 문자열. 위에 게임 이름, 끝에 인사.
    static string BuildCreditsText()
    {
        var sb = new StringBuilder();
        sb.Append("<size=52><b><color=#FFFFFF>BLADEMASTER</color></b></size>\n\n\n");

        TextAsset src = Resources.Load<TextAsset>(CreditsResource);
        string raw = src != null ? src.text : "## CREDITS\n(BM_Credits.txt를 찾지 못함)";
        foreach (string rawLine in raw.Replace("\r", "").Split('\n'))
        {
            string line = rawLine.TrimEnd();
            if (line.StartsWith("## "))
                sb.Append("\n<size=30><b><color=#7FD8FF>").Append(line.Substring(3)).Append("</color></b></size>\n\n");
            else if (line.StartsWith("#"))
                continue;   // 주석
            else if (line.Length == 0)
                sb.Append("<size=12> </size>\n");
            else if (line.Length > 90)
                sb.Append("<size=17><color=#AEB6C2>").Append(line).Append("</color></size>\n");   // 라이선스 전문 같은 긴 문단
            else
                sb.Append(line).Append('\n');
        }

        sb.Append("\n\n\n<size=30><b>Thank you for playing!</b></size>\n\n");
        return sb.ToString();
    }

    static void BuildCloseButton(Transform parent, TMP_FontAsset font, System.Action onClick)
    {
        var go = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -395f);
        rt.sizeDelta = new Vector2(200f, 56f);
        Image bg = go.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0.1f, 0.14f, 0.2f, 1f);
        go.GetComponent<Button>().onClick.AddListener(() => onClick());
        go.AddComponent<ButtonHoverScale>();
        Label(go.transform, font, "닫기 (ESC)", 24, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(200f, 56f));
    }

    static TMP_Text Label(Transform parent, TMP_FontAsset font, string s, float size, FontStyles style, Color color,
        Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = s;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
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

/// 크레딧 자동 스크롤 + ESC 닫기. 직접 휠·드래그하면 3초간 자동 스크롤을 멈춘다.
public class CreditsAutoScroll : MonoBehaviour, IScrollHandler
{
    const float StartDelay = 1.2f;
    const float PixelsPerSecond = 45f;
    const float ResumeAfterInput = 3f;

    ScrollRect scroll;
    System.Action close;
    float resumeAt;

    public void Init(ScrollRect s, System.Action onClose)
    {
        scroll = s;
        close = onClose;
        resumeAt = Time.unscaledTime + StartDelay;
        scroll.onValueChanged.AddListener(_ =>
        {
            if (Input.GetMouseButton(0)) resumeAt = Time.unscaledTime + ResumeAfterInput;   // 드래그 중
        });
    }

    public void OnScroll(PointerEventData eventData) => resumeAt = Time.unscaledTime + ResumeAfterInput;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { close?.Invoke(); return; }
        if (scroll == null || Time.unscaledTime < resumeAt) return;
        if (Input.mouseScrollDelta.y != 0f) { resumeAt = Time.unscaledTime + ResumeAfterInput; return; }

        RectTransform content = scroll.content;
        float maxY = Mathf.Max(0f, content.rect.height - scroll.viewport.rect.height);
        if (content.anchoredPosition.y >= maxY) return;   // 끝까지 가면 멈춤
        content.anchoredPosition = new Vector2(content.anchoredPosition.x,
            Mathf.Min(maxY, content.anchoredPosition.y + PixelsPerSecond * Time.unscaledDeltaTime));
    }
}
