using TMPro;
using UnityEngine;

/// 보완목록 FX-6: 레벨업 순간 플레이어 위 빛기둥 0.5초 + "LEVEL UP" 글자. 끝나면 스스로 사라짐.
/// <see cref="RunLevelController"/>가 3택 패널을 띄우기 전에 재생한다. 슬로모션·히트스탑과 무관하게 실시간으로 흐름.
public class LevelUpFx : MonoBehaviour
{
    public const float Duration = 0.55f;

    static readonly Color PillarColor = new Color(1f, 0.92f, 0.55f, 0.8f);
    static Sprite s_pillar;

    Transform target;
    SpriteRenderer pillar;
    TextMeshPro label;
    float start;

    public static void Play(Transform player)
    {
        if (player == null) return;
        var go = new GameObject("[LevelUpFx]");
        var fx = go.AddComponent<LevelUpFx>();
        fx.target = player;
        fx.Build();
    }

    void Build()
    {
        start = Time.unscaledTime;

        var p = new GameObject("Pillar");
        p.transform.SetParent(transform, false);
        pillar = p.AddComponent<SpriteRenderer>();
        pillar.sprite = PillarSprite();
        pillar.color = PillarColor;
        pillar.sortingOrder = 480;   // 적·플레이어 위, 데미지 숫자(500) 아래

        var l = new GameObject("Label");
        l.transform.SetParent(transform, false);
        label = l.AddComponent<TextMeshPro>();
        label.font = HudFontResolver.GetFont();
        label.text = "LEVEL UP";
        label.fontSize = 6f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.color = new Color(1f, 0.9f, 0.4f, 1f);
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color(0.25f, 0.12f, 0f, 1f);
        label.renderer.sortingOrder = 495;

        Follow();
        Animate(0f);
    }

    void LateUpdate()
    {
        if (target == null) { Destroy(gameObject); return; }
        float k = (Time.unscaledTime - start) / Duration;
        if (k >= 1f) { Destroy(gameObject); return; }
        Follow();
        Animate(k);
    }

    void Follow()
    {
        // 발밑 기준: 플레이어 콜라이더 아래쪽에서 위로 솟음
        Vector3 basePos = target.position;
        if (target.TryGetComponent<Collider2D>(out var col)) basePos = new Vector3(col.bounds.center.x, col.bounds.min.y, 0f);
        transform.position = basePos;
    }

    void Animate(float k)
    {
        // 빛기둥: 0.1초 동안 가늘게→굵게, 이후 가늘어지며 사라짐
        float grow = Mathf.Clamp01(k / 0.18f);
        float fade = 1f - Mathf.Clamp01((k - 0.35f) / 0.65f);
        float width = Mathf.Lerp(0.2f, 1.1f, grow) * Mathf.Lerp(0.6f, 1f, fade);
        pillar.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        pillar.transform.localScale = new Vector3(width, 4.4f, 1f);
        pillar.color = new Color(PillarColor.r, PillarColor.g, PillarColor.b, PillarColor.a * fade);

        // 글자: 머리 위에서 살짝 떠오르며, 처음엔 크게 나타났다 줄어듦
        label.transform.localPosition = new Vector3(0f, 2.6f + 0.6f * k, 0f);
        label.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, grow);
        label.alpha = fade;
    }

    /// 가운데가 밝고 좌우·위쪽으로 부드럽게 사라지는 세로 기둥(1×1 유닛, 크기는 스케일로)
    static Sprite PillarSprite()
    {
        if (s_pillar != null) return s_pillar;
        const int w = 32, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
            float vy = (y + 0.5f) / h;
            float a = Mathf.Pow(1f - dx, 2f) * Mathf.Clamp01(1f - vy) * Mathf.Clamp01(vy * 6f);
            px[y * w + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px);
        tex.Apply();
        s_pillar = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
        return s_pillar;
    }
}
