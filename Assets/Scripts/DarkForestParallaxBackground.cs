using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Dark Forest 에셋 — 캠페인 2번째 맵(인덱스 1) 패럴랙스 배경.</summary>
public static class DarkForestParallaxBackground
{
    const string AssetRoot = "Assets/Dark Forest/Area1 Assets";
    const string ResourcesRoot = "BM/DarkForestParallax";
    const string RootName = "CampaignBackground_DarkForest";
    const float RootScale = 0.92f;
    /// <summary>스포너(±30) + 카메라 여유까지 가로로 타일링.</summary>
    const float HorizontalHalfExtent = 52f;

    static GameObject s_root;

    struct LayerDef
    {
        public string relativePath;
        public float parallax;
        public int sortingOrder;
        public float layerScale;
    }

    // 2026-11-24 플레이 피드백 "플레이어가 움직이는 게 아니라 배경이 플레이어 중심으로 움직이는 느낌":
    // parallax = 카메라 이동을 따라가는 비율(ParallaxLayer). 원래 값이 거꾸로라(하늘 0, 발밑 풀 0.6~0.9) 땅이 카메라와 같이
    // 미끄러졌다 → 먼 하늘 1(화면에 붙음) … 발밑 풀 0(세상에 고정). 타일이 ±52라 어떤 값이어도 끝이 안 보임.
    static readonly LayerDef[] Layers =
    {
        new LayerDef { relativePath = "Background/Sky", parallax = 1f, sortingOrder = -30, layerScale = 1f },
        new LayerDef { relativePath = "Background/Mist", parallax = 0.95f, sortingOrder = -29, layerScale = 1f },
        new LayerDef { relativePath = "Background/Giant Plants", parallax = 0.9f, sortingOrder = -28, layerScale = 0.48f },
        new LayerDef { relativePath = "Background/Tree 7", parallax = 0.85f, sortingOrder = -27, layerScale = 0.48f },
        new LayerDef { relativePath = "Background/Tree 6", parallax = 0.8f, sortingOrder = -26, layerScale = 0.48f },
        new LayerDef { relativePath = "Background/Tree 5", parallax = 0.75f, sortingOrder = -25, layerScale = 0.48f },
        new LayerDef { relativePath = "Background/Tree 4", parallax = 0.7f, sortingOrder = -24, layerScale = 0.48f },
        new LayerDef { relativePath = "Background/Tree 3", parallax = 0.65f, sortingOrder = -23, layerScale = 0.48f },
        new LayerDef { relativePath = "MidGround/Tree 2", parallax = 0.5f, sortingOrder = -22, layerScale = 0.48f },
        new LayerDef { relativePath = "MidGround/Tree 1", parallax = 0.4f, sortingOrder = -21, layerScale = 0.48f },
        new LayerDef { relativePath = "ForGround/FrontGround 1", parallax = 0.06f, sortingOrder = -20, layerScale = 0.58f },
        new LayerDef { relativePath = "ForGround/FrontGround 2", parallax = 0.03f, sortingOrder = -19, layerScale = 0.58f },
        new LayerDef { relativePath = "ForGround/FrontGround 3", parallax = 0f, sortingOrder = -18, layerScale = 0.58f },
        new LayerDef { relativePath = "ForGround/BlackBushes", parallax = 0f, sortingOrder = -17, layerScale = 0.58f },
    };

    public static void SetActive(bool active)
    {
        if (active)
            EnsureBuilt();
        else if (IsRootAlive())
            s_root.SetActive(false);
    }

    static bool IsRootAlive() => s_root != null;

    static void EnsureBuilt()
    {
        if (!IsRootAlive())
            s_root = null;
        else if (!UsesTiledLayout())
        {
            Object.Destroy(s_root);
            s_root = null;
        }

        if (IsRootAlive())
        {
            s_root.SetActive(true);
            ApplyScales();
            return;
        }

        Build();
    }

    static bool UsesTiledLayout()
    {
        if (s_root == null || s_root.transform.childCount == 0)
            return false;

        Transform firstLayer = s_root.transform.GetChild(0);
        return firstLayer.childCount > 0;
    }

    static void Build()
    {
        if (IsRootAlive())
            return;

        s_root = new GameObject(RootName);
        s_root.transform.position = new Vector3(0f, 0.2f, 10f);
        s_root.transform.localScale = Vector3.one * RootScale;

        for (int i = 0; i < Layers.Length; i++)
            CreateTiledLayer(Layers[i]);
    }

    static void CreateTiledLayer(LayerDef layer)
    {
        Sprite sprite = LoadSprite(layer.relativePath);
        if (sprite == null)
        {
            Debug.LogWarning($"[DarkForestParallaxBackground] Sprite missing: {layer.relativePath}");
            return;
        }

        string childName = layer.relativePath.Replace("/", "_");
        var layerRoot = new GameObject(childName);
        layerRoot.transform.SetParent(s_root.transform, false);
        layerRoot.transform.localPosition = Vector3.zero;
        layerRoot.transform.localScale = Vector3.one;

        float tileWorldWidth = GetTileWorldWidth(sprite, layer.layerScale);
        int tilesEachSide = GetTilesEachSide(tileWorldWidth);

        for (int i = -tilesEachSide; i <= tilesEachSide; i++)
        {
            var tile = new GameObject(i == 0 ? "tile" : $"tile_{i}");
            tile.transform.SetParent(layerRoot.transform, false);
            tile.transform.localPosition = new Vector3(i * tileWorldWidth, 0f, 0f);
            tile.transform.localScale = Vector3.one * layer.layerScale;

            var sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = layer.sortingOrder;
        }

        var parallax = layerRoot.AddComponent<ParallaxLayer>();
        parallax.SetParallaxFactor(layer.parallax);
    }

    static float GetTileWorldWidth(Sprite sprite, float layerScale) =>
        sprite.bounds.size.x * RootScale * layerScale;

    static int GetTilesEachSide(float tileWorldWidth)
    {
        if (tileWorldWidth <= 0.01f)
            return 2;
        return Mathf.Max(1, Mathf.CeilToInt(HorizontalHalfExtent / tileWorldWidth) + 1);
    }

    static void ApplyScales()
    {
        if (!IsRootAlive())
            return;

        s_root.transform.localScale = Vector3.one * RootScale;

        for (int i = 0; i < Layers.Length; i++)
        {
            LayerDef layer = Layers[i];
            string childName = layer.relativePath.Replace("/", "_");
            Transform layerRoot = s_root.transform.Find(childName);
            if (layerRoot == null)
                continue;

            Sprite sprite = LoadSprite(layer.relativePath);
            if (sprite == null)
                continue;

            float tileWorldWidth = GetTileWorldWidth(sprite, layer.layerScale);
            int tilesEachSide = GetTilesEachSide(tileWorldWidth);
            int expectedTileCount = tilesEachSide * 2 + 1;

            if (layerRoot.childCount != expectedTileCount)
            {
                for (int c = layerRoot.childCount - 1; c >= 0; c--)
                    Object.Destroy(layerRoot.GetChild(c).gameObject);

                for (int t = -tilesEachSide; t <= tilesEachSide; t++)
                {
                    var tile = new GameObject(t == 0 ? "tile" : $"tile_{t}");
                    tile.transform.SetParent(layerRoot, false);
                    tile.transform.localPosition = new Vector3(t * tileWorldWidth, 0f, 0f);
                    tile.transform.localScale = Vector3.one * layer.layerScale;

                    var sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = layer.sortingOrder;
                }

                continue;
            }

            for (int t = -tilesEachSide; t <= tilesEachSide; t++)
            {
                string tileName = t == 0 ? "tile" : $"tile_{t}";
                Transform tile = layerRoot.Find(tileName);
                if (tile == null)
                    continue;

                tile.localPosition = new Vector3(t * tileWorldWidth, 0f, 0f);
                tile.localScale = Vector3.one * layer.layerScale;
            }
        }
    }

    static Sprite LoadSprite(string relativePath)
    {
#if UNITY_EDITOR
        string path = $"{AssetRoot}/{relativePath}.png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            return sprite;
#endif
        string resourceName = relativePath.Replace("/", "_");
        return Resources.Load<Sprite>($"{ResourcesRoot}/{resourceName}");
    }
}
