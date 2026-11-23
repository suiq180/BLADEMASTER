using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 보스 체력바(전투밸런스 기획서 §8.2). 화면 상단 중앙, 폭 50%, 높이 18px, 이름 + 현재/최대 HP.
/// 등장 시 0.5초 동안 차오름. 지연 바. 분노 해골은 50% 눈금 + 분노 진입 시 채움색 진홍.
public class BossHealthBarHud : MonoBehaviour
{
    // 2026-11-11: 화면 위쪽은 웨이브·처치 HUD와 겹쳐서(이름 글자가 뭉개짐) 화면 아래쪽 가운데로 옮김
    const float BarWidth = 960f, BarHeight = 18f, BottomMargin = 56f;
    const float IntroSeconds = 0.5f, DelayedShrinkSeconds = 0.4f, ScanInterval = 0.25f, FadeOutSeconds = 0.6f;
    static readonly Color FillColor = new Color32(0xE0, 0x40, 0x40, 0xFF);
    static readonly Color EnragedFill = new Color32(0xA0, 0x10, 0x30, 0xFF);

    Canvas canvas;
    CanvasGroup group;
    RectTransform fillRt, delayedRt;
    Image fillImg, enrageTick;
    TMP_Text nameText, hpText;

    IEnemyHealth boss;
    Component bossComp;
    float nextScan, appearTime, delayedFrom = 1f, delayedTo = 1f, delayedStart, hideStart = -1f;

    void OnEnable() => EnemyDamageBridge.EnemyDamaged += OnDamaged;
    void OnDisable() => EnemyDamageBridge.EnemyDamaged -= OnDamaged;

    void OnDamaged(IEnemyHealth target, GameObject go, DamageInfo info, DamageResult result)
    {
        if (target == null || !target.IsBoss) return;
        if (target != boss) Show(target);
        delayedFrom = CurrentDelayed();
        delayedTo = Ratio();
        delayedStart = Time.time;
    }

    float Ratio() => boss == null ? 0f : Mathf.Clamp01(boss.CurrentHealth / (float)Mathf.Max(1, boss.MaxHealth));
    float CurrentDelayed() => Mathf.Lerp(delayedFrom, delayedTo, Mathf.Clamp01((Time.time - delayedStart) / DelayedShrinkSeconds));

    void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + ScanInterval;
            if (boss == null || !IsLiveBoss(bossComp, boss)) TryFindBoss();
        }

        if (canvas == null || !canvas.gameObject.activeSelf) return;

        if (boss == null || bossComp == null || boss.IsDead || !bossComp.gameObject.activeInHierarchy)
        {
            if (hideStart < 0f) hideStart = Time.unscaledTime;
            float k = 1f - (Time.unscaledTime - hideStart) / FadeOutSeconds;
            group.alpha = Mathf.Clamp01(k);
            if (boss != null) SetFill(0f, 0f);
            if (k <= 0f) { canvas.gameObject.SetActive(false); boss = null; bossComp = null; }
            return;
        }

        float intro = Mathf.Clamp01((Time.unscaledTime - appearTime) / IntroSeconds);
        float ratio = Ratio() * intro;
        SetFill(ratio, Mathf.Max(ratio, CurrentDelayed() * intro));
        hpText.text = $"{Mathf.Max(0, boss.CurrentHealth)} / {boss.MaxHealth}";

        bool enraged = (boss is EnragedSkeletonBossAI e && e.IsEnraged) || (boss is MapBossBase mb && mb.IsEnraged);
        fillImg.color = enraged ? EnragedFill : FillColor;
    }

    void SetFill(float ratio, float delayed)
    {
        fillRt.sizeDelta = new Vector2(BarWidth * ratio, BarHeight);
        delayedRt.sizeDelta = new Vector2(BarWidth * delayed, BarHeight);
    }

    /// 보스 종류로 이름을 정함(스테이지 선택 화면 이름과 동일). 스테이지 이름은 스킬 테스트에서 늘 1스테이지라 쓰지 않음.
    public static string DisplayName(IEnemyHealth target) =>
        target is MapBossBase mb ? mb.displayName
        : target is BringerOfDeathBossAI ? "데스 브링어"
        : target is EnragedSkeletonBossAI ? "스켈레톤 보스"
        : "해골 군주";

    /// 지금 필드에서 싸우는 보스(켜진 AI, 살아 있음, 오프스크린 템플릿 아님). 없으면 null.
    public static IEnemyHealth FindLiveBoss()
    {
        foreach (var t in FindObjectsByType<MapBossBase>(FindObjectsSortMode.None))
            if (IsLiveBoss(t, t)) return t;
        foreach (var t in FindObjectsByType<BringerOfDeathBossAI>(FindObjectsSortMode.None))
            if (IsLiveBoss(t, t)) return t;
        foreach (var t in FindObjectsByType<EnragedSkeletonBossAI>(FindObjectsSortMode.None))
            if (IsLiveBoss(t, t)) return t;
        foreach (var t in FindObjectsByType<BossAI>(FindObjectsSortMode.None))
            if (IsLiveBoss(t, t)) return t;
        return null;
    }

    static bool IsLiveBoss(Component c, IEnemyHealth h) =>
        c != null && h != null && !h.IsDead && c.gameObject.activeInHierarchy && h is Behaviour b && b.enabled
        && !CampaignSpawnTemplates.IsOffscreenTemplate(c.transform);

    void TryFindBoss()
    {
        IEnemyHealth live = FindLiveBoss();
        if (live != null) Show(live);
    }

    void Show(IEnemyHealth target)
    {
        EnsureUi();
        boss = target;
        bossComp = target as Component;
        appearTime = Time.unscaledTime;
        delayedFrom = delayedTo = Ratio();
        delayedStart = Time.time;
        hideStart = -1f;
        group.alpha = 1f;
        canvas.gameObject.SetActive(true);

        nameText.text = DisplayName(target);

        // 분노 해골: 분노가 시작되는 체력 지점에 눈금
        if (target is EnragedSkeletonBossAI enr)
        {
            enrageTick.enabled = true;
            enrageTick.rectTransform.anchoredPosition = new Vector2(BarWidth * enr.enrageHealthRatio, 0f);
        }
        else if (target is MapBossBase mapBoss)
        {
            enrageTick.enabled = true;
            enrageTick.rectTransform.anchoredPosition = new Vector2(BarWidth * mapBoss.enrageHealthRatio, 0f);
        }
        else enrageTick.enabled = false;
    }

    void EnsureUi()
    {
        if (canvas != null) return;
        var canvasGo = new GameObject("BossHealthBarCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55; // GameHudRoot(50) 위, 웨이브 보상(100)·게임오버(32000) 아래
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        group = canvasGo.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        TMP_FontAsset font = HudFontResolver.GetFont();

        var frame = Rect("Frame", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, BottomMargin), new Vector2(BarWidth + 6f, BarHeight + 6f), new Color(0f, 0f, 0f, 0.75f)).transform;
        var bg = Rect("Bg", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(BarWidth, BarHeight), new Color(0.15f, 0.04f, 0.05f, 1f)).transform;
        delayedRt = Rect("Delayed", bg, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero,
            new Vector2(BarWidth, BarHeight), new Color(1f, 1f, 1f, 0.85f)).GetComponent<RectTransform>();
        var fillGo = Rect("Fill", bg, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero,
            new Vector2(BarWidth, BarHeight), FillColor);
        fillRt = fillGo.GetComponent<RectTransform>();
        fillImg = fillGo.GetComponent<Image>();
        enrageTick = Rect("EnrageTick", bg, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(3f, BarHeight + 10f), new Color(1f, 0.85f, 0.3f, 1f)).GetComponent<Image>();

        nameText = Label("Name", frame, font, 26, FontStyles.Bold, TextAlignmentOptions.Bottom,
            new Vector2(0f, BarHeight * 0.5f + 20f), new Vector2(BarWidth, 36f));
        hpText = Label("Hp", bg, font, 15, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(BarWidth, BarHeight));
        canvasGo.SetActive(false);
    }

    static GameObject Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style,
        TextAlignmentOptions align, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = Color.white;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color(0f, 0f, 0f, 0.85f);
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        return t;
    }
}
