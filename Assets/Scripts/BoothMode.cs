using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// 보완목록 BT-2·BT-3: 부스(전시) 모드. 실행 인자 "-booth" 또는 타이틀에서 Ctrl+Shift+B로 켜고 끔(PlayerPrefs 저장).
/// - 짧은 판: 스테이지 1만, 웨이브 5개 + 보스(관람객 1인 5~7분). 스테이지 1을 깨면 런 완료.
/// - 판이 끝나면(게임오버·런 완료) 10초 뒤 자동으로 타이틀.
public static class BoothMode
{
    const string PrefKey = "BM_BoothMode";
    public const int NormalWaves = 5;
    public const float AutoReturnSeconds = 10f;

    public static bool Enabled =>
        PlayerPrefs.GetInt(PrefKey, 0) != 0 || System.Environment.CommandLine.Contains("-booth");

    public static void Toggle()
    {
        PlayerPrefs.SetInt(PrefKey, Enabled ? 0 : 1);
        PlayerPrefs.Save();
    }

    /// 한 맵의 일반 웨이브 수(배너·일시정지 표시용)
    public static int NormalWaveCount => Enabled ? NormalWaves : 8;

    /// 판 종료 화면에 붙여 10초 카운트다운 후 타이틀로. 부스 모드가 아니면 아무것도 안 함.
    public static void AttachAutoReturn(GameObject screenRoot, Transform labelParent, TMP_FontAsset font, Vector2 labelPos)
    {
        if (!Enabled || screenRoot == null) return;
        var r = screenRoot.GetComponent<BoothAutoReturn>() ?? screenRoot.AddComponent<BoothAutoReturn>();
        r.Init(labelParent, font, labelPos);
    }
}

/// 부스 모드 판 종료 화면 카운트다운(실시간 — 게임오버는 timeScale 0).
public class BoothAutoReturn : MonoBehaviour
{
    TMP_Text label;
    float endAt;

    public void Init(Transform parent, TMP_FontAsset font, Vector2 pos)
    {
        endAt = Time.unscaledTime + BoothMode.AutoReturnSeconds;
        if (label != null || parent == null) return;
        var go = new GameObject("BoothCountdown", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = 22;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.75f, 0.8f, 0.9f);
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(600f, 32f);
        label = t;
    }

    void Update()
    {
        float left = endAt - Time.unscaledTime;
        if (label != null) label.text = $"{Mathf.CeilToInt(Mathf.Max(0f, left))}초 후 타이틀로";
        if (left > 0f) return;
        enabled = false;
        Time.timeScale = 1f;
        RunSessionState.MarkDied();   // 다음 관람객은 새 런
        SceneManager.LoadScene("TitleScene");
        // 게임오버 화면은 씬이 바뀌어도 남으므로(DontDestroyOnLoad) 직접 지움. 클리어 화면은 씬과 함께 사라짐
        if (GetComponent<GameOverScreen>() != null) Destroy(gameObject);
    }
}
