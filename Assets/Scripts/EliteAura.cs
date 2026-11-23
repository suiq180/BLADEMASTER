using UnityEngine;

/// 보완목록 FX-3: 정예가 색만 달라 구분이 어렵던 문제 → 발밑에 은은하게 맥박치는 타원 오라.
/// 금색 정예 / 빨간 크림슨. <see cref="CombatBalance.ApplyToSpawnedEnemy"/>가 정예 판정 때 붙인다.
/// (머리 위 체력바 금테·빨간 테는 EnemyHealthBars가 이미 함)
[DisallowMultipleComponent]
public class EliteAura : MonoBehaviour
{
    static readonly Color EliteColor = new Color(1f, 0.82f, 0.3f, 0.55f);
    static readonly Color CrimsonColor = new Color(1f, 0.25f, 0.2f, 0.6f);
    static Sprite s_ellipse;

    SpriteRenderer aura, body;
    Collider2D col;
    Color baseColor;

    public static void Attach(GameObject enemy, EliteMarker.Kind kind)
    {
        if (enemy == null) return;
        var a = enemy.GetComponent<EliteAura>() ?? enemy.AddComponent<EliteAura>();
        a.baseColor = kind == EliteMarker.Kind.Crimson ? CrimsonColor : EliteColor;
        if (a.aura != null) a.aura.color = a.baseColor;
    }

    void Start()
    {
        col = GetComponent<Collider2D>();
        body = GetComponent<SpriteRenderer>();
        var go = new GameObject("EliteAura");
        // 부모를 두지 않음: AI가 좌우 반전에 localScale.x를 써서 자식이면 오라가 같이 뒤집히고 크기가 흔들림
        aura = go.AddComponent<SpriteRenderer>();
        aura.sprite = Ellipse();
        aura.color = baseColor;
        if (body != null)
        {
            aura.sortingLayerID = body.sortingLayerID;
            aura.sortingOrder = body.sortingOrder - 1;   // 몸 뒤
        }
    }

    void LateUpdate()
    {
        if (aura == null) return;
        // 죽어서 콜라이더가 꺼지면 오라도 끔(시체 페이드 중엔 안 보이게)
        bool alive = col != null && col.enabled;
        aura.enabled = alive;
        if (!alive) return;

        Bounds b = col.bounds;
        float width = Mathf.Max(0.8f, b.size.x * 2.6f);
        aura.transform.position = new Vector3(b.center.x, b.min.y + 0.02f, 0f);
        aura.transform.localScale = new Vector3(width, width * 0.28f, 1f);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
        aura.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * pulse);
    }

    void OnDestroy()
    {
        if (aura != null) Destroy(aura.gameObject);
    }

    /// 가장자리가 부드럽게 사라지는 1유닛 원(가로세로 비율은 스케일로)
    static Sprite Ellipse()
    {
        if (s_ellipse != null) return s_ellipse;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01(1f - d);
            px[y * size + x] = new Color(1f, 1f, 1f, a * a);
        }
        tex.SetPixels(px);
        tex.Apply();
        s_ellipse = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return s_ellipse;
    }
}
