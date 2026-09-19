using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// FREE Parallax Forest Background HQ — 캠페인 3번째 맵(인덱스 2) 배경 런타임 생성.
/// </summary>
public static class HqForestParallaxBackground
{
    const string AssetFolder = "Assets/FREE Parallax Forest Background HQ/Parallax Forest Background";
    const string ResourcesFolder = "BM/HqForestParallax";
    const string RootName = "CampaignBackground_ForestHQ";

    static GameObject s_root;

    struct LayerDef
    {
        public string spriteName;
        public float parallax;
        public int sortingOrder;
    }

    static readonly LayerDef[] Layers =
    {
        new LayerDef { spriteName = "01_Sky", parallax = 0f, sortingOrder = -30 },
        new LayerDef { spriteName = "02_Forest", parallax = 0.06f, sortingOrder = -29 },
        new LayerDef { spriteName = "03_Forest", parallax = 0.14f, sortingOrder = -28 },
        new LayerDef { spriteName = "04_Forest", parallax = 0.22f, sortingOrder = -27 },
        new LayerDef { spriteName = "05_Forest", parallax = 0.32f, sortingOrder = -26 },
        new LayerDef { spriteName = "06_Particles", parallax = 0.42f, sortingOrder = -25 },
        new LayerDef { spriteName = "07_Forest", parallax = 0.52f, sortingOrder = -24 },
        new LayerDef { spriteName = "08_Particles", parallax = 0.62f, sortingOrder = -23 },
        new LayerDef { spriteName = "09_Bushes", parallax = 0.74f, sortingOrder = -22 },
        new LayerDef { spriteName = "10_Mist", parallax = 0.88f, sortingOrder = -21 },
    };

    public static void SetActive(bool active)
    {
        if (s_root == null && active)
            Build();

        if (s_root != null)
            s_root.SetActive(active);
    }

    public static void DestroyIfCreated()
    {
        if (s_root == null) return;
        Object.Destroy(s_root);
        s_root = null;
    }

    public static void Build()
    {
        if (s_root != null)
            return;

        s_root = new GameObject(RootName);
        s_root.transform.position = new Vector3(0f, 0.5f, 10f);
        s_root.transform.localScale = Vector3.one * 2.55f;

        for (int i = 0; i < Layers.Length; i++)
        {
            LayerDef layer = Layers[i];
            Sprite sprite = LoadSprite(layer.spriteName);
            if (sprite == null)
            {
                Debug.LogWarning($"[HqForestParallaxBackground] Sprite missing: {layer.spriteName}");
                continue;
            }

            var go = new GameObject(layer.spriteName);
            go.transform.SetParent(s_root.transform, false);
            go.transform.localPosition = Vector3.zero;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = layer.sortingOrder;

            var parallax = go.AddComponent<ParallaxLayer>();
            SetParallaxFactor(parallax, layer.parallax);
        }
    }

    static void SetParallaxFactor(ParallaxLayer layer, float factor)
    {
        if (layer == null) return;
        var so = new SerializedObject(layer);
        SerializedProperty prop = so.FindProperty("parallaxFactor");
        if (prop != null)
        {
            prop.floatValue = factor;
            so.ApplyModifiedPropertiesWithoutUndo();
            return;
        }

        // Fallback if field rename: use reflection-free default from AddComponent (0.5) — editor only path above
    }

    static Sprite LoadSprite(string spriteName)
    {
#if UNITY_EDITOR
        string path = $"{AssetFolder}/{spriteName}.png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            return sprite;
#endif
        return Resources.Load<Sprite>($"{ResourcesFolder}/{spriteName}");
    }
}
