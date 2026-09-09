using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>어둠의 삼림 — 씬 흰색 Ground 대신 Dark Forest 지면 스프라이트.</summary>
public static class DarkForestGroundVisual
{
    const string AssetRoot = "Assets/Dark Forest/Area1 Assets/MidGround";
    const string ResourcesRoot = "BM/DarkForestGround";
    const string RootName = "CampaignGround_DarkForest";
    const float HorizontalHalfExtent = 52f;

    static GameObject s_root;
    static SpriteRenderer s_sceneGroundRenderer;
    static bool s_sceneGroundRendererWasEnabled = true;

    struct GroundLayerDef
    {
        public string fileName;
        public float localY;
        public float scale;
        public int sortingOrder;
    }

    static readonly GroundLayerDef[] Layers =
    {
        new GroundLayerDef { fileName = "MainGround", localY = -4.05f, scale = 0.46f, sortingOrder = -14 },
        new GroundLayerDef { fileName = "Ground 2", localY = -3.35f, scale = 0.44f, sortingOrder = -12 },
        new GroundLayerDef { fileName = "Ground 3", localY = -3.05f, scale = 0.44f, sortingOrder = -11 },
        new GroundLayerDef { fileName = "Ground 1", localY = -2.78f, scale = 0.46f, sortingOrder = -10 },
    };

    public static void SetActive(bool active)
    {
        SetSceneGroundVisible(!active);

        if (active)
            EnsureBuilt();
        else if (s_root != null)
            s_root.SetActive(false);
    }

    static void SetSceneGroundVisible(bool visible)
    {
        CacheSceneGround();
        if (s_sceneGroundRenderer == null)
            return;

        if (!visible)
        {
            s_sceneGroundRendererWasEnabled = s_sceneGroundRenderer.enabled;
            s_sceneGroundRenderer.enabled = false;
            return;
        }

        s_sceneGroundRenderer.enabled = s_sceneGroundRendererWasEnabled;
    }

    static void CacheSceneGround()
    {
        if (s_sceneGroundRenderer != null)
            return;

        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
            s_sceneGroundRenderer = ground.GetComponent<SpriteRenderer>();
    }

    static void EnsureBuilt()
    {
        if (s_root == null)
            Build();
        else
            s_root.SetActive(true);
    }

    static void Build()
    {
        if (s_root != null)
            Object.Destroy(s_root);

        s_root = new GameObject(RootName);

        for (int i = 0; i < Layers.Length; i++)
            CreateTiledStrip(Layers[i]);
    }

    static void CreateTiledStrip(GroundLayerDef layer)
    {
        Sprite sprite = LoadSprite(layer.fileName);
        if (sprite == null)
        {
            Debug.LogWarning($"[DarkForestGroundVisual] Sprite missing: {layer.fileName}");
            return;
        }

        var stripRoot = new GameObject(layer.fileName.Replace(" ", "_"));
        stripRoot.transform.SetParent(s_root.transform, false);
        stripRoot.transform.localPosition = new Vector3(0f, layer.localY, 0f);

        float tileWorldWidth = sprite.bounds.size.x * layer.scale;
        int tilesEachSide = GetTilesEachSide(tileWorldWidth);

        for (int i = -tilesEachSide; i <= tilesEachSide; i++)
        {
            var tile = new GameObject(i == 0 ? "tile" : $"tile_{i}");
            tile.transform.SetParent(stripRoot.transform, false);
            tile.transform.localPosition = new Vector3(i * tileWorldWidth, 0f, 0f);
            tile.transform.localScale = Vector3.one * layer.scale;

            var sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = layer.sortingOrder;
        }
    }

    static int GetTilesEachSide(float tileWorldWidth)
    {
        if (tileWorldWidth <= 0.01f)
            return 2;
        return Mathf.Max(1, Mathf.CeilToInt(HorizontalHalfExtent / tileWorldWidth) + 1);
    }

    static Sprite LoadSprite(string fileName)
    {
#if UNITY_EDITOR
        string path = $"{AssetRoot}/{fileName}.png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            return sprite;
#endif
        return Resources.Load<Sprite>($"{ResourcesRoot}/{fileName}");
    }
}
