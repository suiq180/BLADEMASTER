using UnityEngine;

/// 전투 피드백 표시 설정(전투밸런스 기획서 §8). 설정 메뉴 토글이 PlayerPrefs로 저장한다.
public static class CombatFeedbackSettings
{
    const string PrefDamageNumbers = "BM_DamageNumbers";

    /// 데미지 숫자 표시. 기본 켜짐(기획서 D-3).
    public static bool DamageNumbersEnabled
    {
        get => PlayerPrefs.GetInt(PrefDamageNumbers, 1) != 0;
        set { PlayerPrefs.SetInt(PrefDamageNumbers, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    static Sprite s_pixelLeft;

    /// 1×1 흰 스프라이트, 피벗 왼쪽 가운데 — 체력바 채움을 X 스케일로 줄이면 오른쪽부터 줄어든다.
    public static Sprite PixelLeft
    {
        get
        {
            if (s_pixelLeft != null) return s_pixelLeft;
            Texture2D tex = Texture2D.whiteTexture;
            s_pixelLeft = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0f, 0.5f), tex.width);
            return s_pixelLeft;
        }
    }
}
