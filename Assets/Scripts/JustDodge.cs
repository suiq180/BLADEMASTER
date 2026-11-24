using System.Collections;
using UnityEngine;

// 저스트 회피(저스트회피 기획서 2026-11-24). 대시를 누른 직후 짧은 구간에 "피할 수 있는 공격"이 닿으면
// 피해 0 + 스태미나 환급 + 대시 쿨 초기화 + 잠깐 무적 + 슬로모션. 판정은 PlayerController.TakeDamage에 있다.

/// 플레이어가 받는 피해의 종류(기획서 §2.2). Strike·Projectile만 저스트 회피 가능.
public enum HitKind
{
    /// 한 번 맞는 공격(몹 근접, 보스 베기·손·돌진). 기본값.
    Strike,
    /// 투사체. 저스트로 피하면 사라지지 않고 몸을 지나감.
    Projectile,
    /// 장판·지속 피해·큰 범위 폭발. 위치로 피해야 함(저스트 불가).
    Hazard,
    /// 연출·강제 피해(튜토리얼). 저스트 불가.
    Scripted,
}

/// TakeDamage 결과. 투사체가 계속 날아갈지 정할 때 씀.
public enum DamageOutcome
{
    /// 실제로 피해가 들어감.
    Hit,
    /// 무적·사망·데모 등으로 무시됨.
    Ignored,
    /// 저스트 회피 성공(피해 0).
    JustDodged,
}

/// 저스트 회피 판정 길이(기획서 §6.1). 부스 모드 → PlayerPrefs(보통/넉넉) → 설정 파일 순서로 정한다.
public static class JustDodgeSettings
{
    public const string PrefKey = "BM_JustDodgeEasy";

    /// 설정 메뉴의 "저스트 회피 판정: 넉넉" 여부(저장됨). 기본 보통.
    public static bool EasyPreference
    {
        get => PlayerPrefs.GetInt(PrefKey, 0) == 1;
        set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// 실제로 넉넉 판정인지. 부스 모드에선 설정과 상관없이 넉넉(관람객이 짧은 시간에 손맛을 보게).
    public static bool IsEasy => BoothMode.Enabled || EasyPreference;

    public static float WindowSeconds
    {
        get
        {
            var j = CombatBalanceConfig.Active.justDodge;
            return Mathf.Max(0.01f, IsEasy ? j.windowSecondsEasy : j.windowSeconds);
        }
    }

    public static string ModeLabel => IsEasy ? "넉넉" : "보통";
}

/// 저스트 회피 성공 연출: 잔상 · "JUST" 글자 · 소리 · 슬로모션(기획서 §2.3·§2.4). 화면 흔들림은 넣지 않음.
public class JustDodgeFx : MonoBehaviour
{
    static JustDodgeFx s_runner;

    static JustDodgeFx Runner
    {
        get
        {
            if (s_runner == null)
            {
                var go = new GameObject("[JustDodgeFx]");
                DontDestroyOnLoad(go);
                s_runner = go.AddComponent<JustDodgeFx>();
            }
            return s_runner;
        }
    }

    public static void Play(PlayerController pc)
    {
        if (pc == null) return;
        var j = CombatBalanceConfig.Active.justDodge;
        ComboReactionPopup.Spawn(pc.transform.position + Vector3.up * 1.9f, "JUST", new Color(0.65f, 0.95f, 1f));
        if (AudioManager.Instance != null) AudioManager.Instance.PlayJustDodge();
        Runner.StartCoroutine(Runner.AfterImages(pc));
        if (j.slowSeconds > 0f && j.slowScale > 0f && j.slowScale < 1f)
            Runner.StartCoroutine(SlowMo(j.slowScale, j.slowSeconds));
    }

    /// 잔상 3개: 0.03초 간격으로 지금 모습을 흰색으로 남기고 0.2초 동안 사라짐.
    IEnumerator AfterImages(PlayerController pc)
    {
        var src = pc.GetComponent<SpriteRenderer>();
        if (src == null) src = pc.GetComponentInChildren<SpriteRenderer>();
        if (src == null) yield break;
        for (int i = 0; i < 3; i++)
        {
            if (src == null || src.sprite == null) yield break;
            var go = new GameObject("JustAfterImage");
            go.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
            go.transform.localScale = src.transform.lossyScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = src.sprite;
            sr.flipX = src.flipX;
            sr.flipY = src.flipY;
            sr.sortingLayerID = src.sortingLayerID;
            sr.sortingOrder = src.sortingOrder - 1;
            sr.color = new Color(0.85f, 0.97f, 1f, 0.6f);
            StartCoroutine(Fade(sr, 0.2f));
            yield return new WaitForSecondsRealtime(0.03f);
        }
    }

    static IEnumerator Fade(SpriteRenderer sr, float seconds)
    {
        Color c = sr.color;
        for (float t = 0f; t < seconds && sr != null; t += Time.unscaledDeltaTime)
        {
            sr.color = new Color(c.r, c.g, c.b, c.a * (1f - t / seconds));
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    /// 슬로모션(실시간 기준). 다른 창(3택·일시정지·인벤 교체·히트스탑)이 시간을 잡고 있으면 건드리지 않는다.
    static IEnumerator SlowMo(float scale, float seconds)
    {
        if (!Mathf.Approximately(Time.timeScale, 1f)) yield break;
        Time.timeScale = scale;
        yield return new WaitForSecondsRealtime(seconds);
        if (Mathf.Approximately(Time.timeScale, scale))
            Time.timeScale = 1f;
    }
}
