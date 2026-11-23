using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 맵 3(사신의 숲) 바닥(2026-11-23). 배경 팩(FREE Parallax Forest HQ)에 바닥 그림이 없어 씬의 흰 Ground 네모가
/// 그대로 보였다. 맵 2 팩의 풀 지면 스프라이트를 짙은 남색으로 칠해(배경 덤불 실루엣 색) 바닥 띠를 만든다.
/// 위치는 이미지 안에서 풀이 실제로 그려진 높이(측정값 vTop)를 써서, 풀 윗선이 바닥 콜라이더 윗면 근처에 오게 맞춘다.
/// (맵 2의 DarkForestGroundVisual 띠는 화면 아래로 빠져 있어 안 보이고, 맵 2의 풀은 배경 전경 레이어가 그린다.)
/// </summary>
public static class HqForestGroundVisual
{
    const string AssetRoot = "Assets/Dark Forest/Area1 Assets/MidGround";
    const string ResourcesRoot = "BM/DarkForestGround";
    const string RootName = "CampaignGround_ForestHQ";
    const float HorizontalHalfExtent = 52f;
    const float Scale = 0.6f;

    static GameObject s_root;
    static SpriteRenderer s_sceneGroundRenderer;
    static bool s_sceneGroundRendererWasEnabled = true;

    struct Layer
    {
        public string fileName;
        public float vTop;      // 이미지 아래에서부터 잰 풀 윗선 비율(0~1)
        public float worldTop;  // 풀 윗선을 놓을 월드 Y(바닥 콜라이더 윗면 ≈ -3.59)
        public Color tint;
        public int sortingOrder;
    }

    static readonly Layer[] Layers =
    {
        // 뒤 띠: 조금 위, 밝은 남색(안개 낀 먼 풀) — 깊이감
        new Layer { fileName = "Ground 3", vTop = 0.228f, worldTop = -3.15f, tint = new Color(1f, 0.52f, 0.6f, 1f), sortingOrder = -12 },
        // 앞 띠: 발밑. 짙은 남색(#141C2E 근처). 발이 풀에 살짝 묻히게 콜라이더보다 약간 위
        new Layer { fileName = "MainGround", vTop = 0.218f, worldTop = -3.45f, tint = new Color(1f, 0.24f, 0.26f, 1f), sortingOrder = -10 },
    };

    public static void SetActive(bool active)
    {
        SetSceneGroundVisible(!active);
        if (active)
        {
            if (s_root == null) Build();
            else s_root.SetActive(true);
        }
        else if (s_root != null)
            s_root.SetActive(false);
    }

    static void SetSceneGroundVisible(bool visible)
    {
        if (s_sceneGroundRenderer == null)
        {
            GameObject ground = GameObject.Find("Ground");
            if (ground != null) s_sceneGroundRenderer = ground.GetComponent<SpriteRenderer>();
        }
        if (s_sceneGroundRenderer == null) return;

        if (!visible)
        {
            s_sceneGroundRendererWasEnabled = s_sceneGroundRenderer.enabled;
            s_sceneGroundRenderer.enabled = false;
            return;
        }
        s_sceneGroundRenderer.enabled = s_sceneGroundRendererWasEnabled;
    }

    static void Build()
    {
        s_root = new GameObject(RootName);
        foreach (Layer layer in Layers)
            CreateStrip(layer);
    }

    static void CreateStrip(Layer layer)
    {
        Sprite sprite = LoadSprite(layer.fileName);
        if (sprite == null)
        {
            Debug.LogWarning($"[HqForestGroundVisual] Sprite missing: {layer.fileName}");
            return;
        }

        float worldW = sprite.bounds.size.x * Scale;
        float worldH = sprite.bounds.size.y * Scale;
        // 피벗이 가운데라고 보고(팩 기본값) 풀 윗선이 worldTop에 오도록 띠 중심 Y를 잡는다.
        float pivotV = sprite.pivot.y / sprite.rect.height;
        float centerY = layer.worldTop - (layer.vTop - pivotV) * worldH;

        var strip = new GameObject(layer.fileName.Replace(" ", "_"));
        strip.transform.SetParent(s_root.transform, false);
        strip.transform.localPosition = new Vector3(0f, centerY, 0f);

        // 이미지 좌우 끝이 들쭉날쭉(투명)이라 딱 붙이면 이음새에 틈이 보인다 → 3% 겹쳐 놓는다.
        float step = worldW * 0.97f;
        int each = step <= 0.01f ? 2 : Mathf.Max(1, Mathf.CeilToInt(HorizontalHalfExtent / step) + 1);
        for (int i = -each; i <= each; i++)
        {
            var tile = new GameObject(i == 0 ? "tile" : $"tile_{i}");
            tile.transform.SetParent(strip.transform, false);
            tile.transform.localPosition = new Vector3(i * step, 0f, 0f);
            tile.transform.localScale = Vector3.one * Scale;
            var sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = layer.tint;
            sr.sortingOrder = layer.sortingOrder;
        }
    }

    static Sprite LoadSprite(string fileName)
    {
#if UNITY_EDITOR
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AssetRoot}/{fileName}.png");
        if (sprite != null) return sprite;
#endif
        return Resources.Load<Sprite>($"{ResourcesRoot}/{fileName}");
    }
}
