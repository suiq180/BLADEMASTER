using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 웨이브 시작 배너(보완목록 ST-3)와 보스 등장 연출(ST-4). <see cref="StageManager.WaveStarted"/>를 받아 동작.
/// - 일반 웨이브: 화면 위쪽에 "웨이브 3 / 8" + 성향 문구(정예 웨이브·떼거리)를 1.6초.
/// - 보스 웨이브: 2초 동안 시간을 멈추고 화면을 어둡게 한 뒤 "BOSS" + 보스 이름. 끝나면 보스 체력바가 차오름.
///   시간은 이 연출이 멈췄을 때만, 다른 창(일시정지·3택·인벤 교체)이 없을 때만 되돌린다.
public class WaveAnnouncer : MonoBehaviour
{
    const float BannerSeconds = 1.6f, FadeSeconds = 0.25f;
    const float BossIntroSeconds = 2f, BossDim = 0.6f;

    Canvas canvas;
    CanvasGroup group;
    Image dim;
    TMP_Text title, subtitle;
    Coroutine running;

    const float LastKillSlowScale = 0.3f, LastKillSlowSeconds = 0.15f;

    void OnEnable()
    {
        StageManager.WaveStarted += OnWaveStarted;
        StageManager.WaveCleared += OnWaveCleared;
    }

    void OnDisable()
    {
        StageManager.WaveStarted -= OnWaveStarted;
        StageManager.WaveCleared -= OnWaveCleared;
    }

    /// 보완목록 FX-5: 웨이브 마지막 1마리 처치 순간 0.15초(실시간) 슬로모션
    void OnWaveCleared(int index, bool bossWave, int kills)
    {
        if (SkillTestSession.FreezeWaveProgression) return;
        StartCoroutine(LastKillSlowMo());
    }

    IEnumerator LastKillSlowMo()
    {
        // 마지막 타격의 히트스탑(timeScale 0, 0.07~0.09초)이 끝나길 잠깐 기다림.
        // 그래도 0이면 3택·인벤 교체 같은 창이 시간을 잡은 것이라 슬로모션은 건너뜀.
        for (float waited = 0f; Time.timeScale == 0f && waited < 0.15f; waited += Time.unscaledDeltaTime)
            yield return null;
        if (!Mathf.Approximately(Time.timeScale, 1f)) yield break;

        Time.timeScale = LastKillSlowScale;
        yield return new WaitForSecondsRealtime(LastKillSlowSeconds);
        // 그 사이 3택·일시정지가 시간을 0으로 잡았으면 건드리지 않음
        if (Mathf.Approximately(Time.timeScale, LastKillSlowScale))
            Time.timeScale = 1f;
    }

    void OnWaveStarted(int index, bool bossWave)
    {
        if (SkillTestSession.FreezeWaveProgression) return;
        EnsureUi();
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(bossWave ? BossIntro() : WaveBanner(index));
    }

    IEnumerator WaveBanner(int index)
    {
        int campaign = RunSessionState.SelectedCampaignStageIndex;
        StageManager stage = GameRefs.GetStageManager();
        string tag = CampaignWaveComposition.WaveTag(campaign, index);

        title.text = $"웨이브 {index + 1} / {BoothMode.NormalWaveCount}";
        title.color = tag != null && tag.StartsWith("정예") ? new Color(1f, 0.85f, 0.4f) : Color.white;
        // 첫 웨이브에는 맵 이름, 나머지는 성향 문구
        subtitle.text = index == 0 && stage != null && !string.IsNullOrEmpty(stage.CampaignDisplayName)
            ? stage.CampaignDisplayName
            : tag ?? "";
        dim.color = new Color(0f, 0f, 0f, 0f);
        SetLayout(boss: false);

        yield return Fade(0f, 1f);
        yield return new WaitForSecondsRealtime(BannerSeconds);
        yield return Fade(1f, 0f);
        canvas.gameObject.SetActive(false);
        running = null;
    }

    IEnumerator BossIntro()
    {
        // 보스는 WaveStarted 직후 PrepareBossWave에서 켜지므로 한 프레임 기다렸다가 찾음
        yield return null;
        IEnemyHealth boss = BossHealthBarHud.FindLiveBoss();

        title.text = "BOSS";
        title.color = new Color(1f, 0.3f, 0.3f);
        subtitle.text = boss != null ? BossHealthBarHud.DisplayName(boss) : "";
        SetLayout(boss: true);

        bool froze = Mathf.Approximately(Time.timeScale, 1f);
        if (froze) Time.timeScale = 0f;

        float t = 0f;
        group.alpha = 1f;
        canvas.gameObject.SetActive(true);
        while (t < BossIntroSeconds)
        {
            t += Time.unscaledDeltaTime;
            float inK = Mathf.Clamp01(t / 0.3f), outK = Mathf.Clamp01((BossIntroSeconds - t) / 0.3f);
            float k = Mathf.Min(inK, outK);
            dim.color = new Color(0f, 0f, 0f, BossDim * k);
            title.alpha = subtitle.alpha = k;
            title.transform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, inK);
            yield return null;
        }

        if (froze && Time.timeScale == 0f && !OtherPauseActive())
            Time.timeScale = 1f;
        canvas.gameObject.SetActive(false);
        running = null;
    }

    static bool OtherPauseActive()
    {
        var pause = FindAnyObjectByType<PauseManager>();
        if (pause != null && pause.IsPaused) return true;
        if (WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting) return true;
        var inv = FindAnyObjectByType<RunInventoryManager>();
        return inv != null && inv.IsSwapModeActive;
    }

    IEnumerator Fade(float from, float to)
    {
        canvas.gameObject.SetActive(true);
        title.alpha = subtitle.alpha = 1f;
        title.transform.localScale = Vector3.one;
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeSeconds);
            yield return null;
        }
        group.alpha = to;
    }

    void SetLayout(bool boss)
    {
        // 일반 배너는 화면 위쪽(체력바·HUD를 가리지 않게), 보스는 화면 가운데 크게
        title.fontSize = boss ? 96 : 58;
        subtitle.fontSize = boss ? 48 : 30;
        title.rectTransform.anchoredPosition = new Vector2(0f, boss ? 60f : 300f);
        subtitle.rectTransform.anchoredPosition = new Vector2(0f, boss ? -30f : 240f);
    }

    void EnsureUi()
    {
        if (canvas != null) return;
        var go = new GameObject("WaveAnnouncerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;   // 보스 체력바(55) 위, 웨이브 보상(100) 아래
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dimGo.transform.SetParent(go.transform, false);
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = dimRt.offsetMax = Vector2.zero;
        dim = dimGo.GetComponent<Image>();
        dim.raycastTarget = false;

        TMP_FontAsset font = HudFontResolver.GetFont();
        title = Label(go.transform, font, FontStyles.Bold);
        subtitle = Label(go.transform, font, FontStyles.Bold);
        go.SetActive(false);
    }

    static TMP_Text Label(Transform parent, TMP_FontAsset font, FontStyles style)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.outlineWidth = 0.22f;
        t.outlineColor = new Color(0f, 0f, 0f, 0.9f);
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1400f, 120f);
        return t;
    }
}
