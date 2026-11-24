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

    // 2026-11-24: 패럴랙스 방향을 바로잡음(먼 하늘 1 … 가까운 덤불 0.45). 맵 2와 같은 이유.
    // 이 팩은 레이어마다 그림 한 장(폭 약 49)이라, 카메라가 벽(±25)까지 가도 끝이 안 보이려면 0.4 이상이어야 함.
    // 발밑 바닥은 세상에 고정된 HqForestGroundVisual이 맡음.
    static readonly LayerDef[] Layers =
    {
        new LayerDef { spriteName = "01_Sky", parallax = 1f, sortingOrder = -30 },
        new LayerDef { spriteName = "02_Forest", parallax = 0.92f, sortingOrder = -29 },
        new LayerDef { spriteName = "03_Forest", parallax = 0.85f, sortingOrder = -28 },
        new LayerDef { spriteName = "04_Forest", parallax = 0.78f, sortingOrder = -27 },
        new LayerDef { spriteName = "05_Forest", parallax = 0.7f, sortingOrder = -26 },
        new LayerDef { spriteName = "06_Particles", parallax = 0.62f, sortingOrder = -25 },
        new LayerDef { spriteName = "07_Forest", parallax = 0.55f, sortingOrder = -24 },
        new LayerDef { spriteName = "08_Particles", parallax = 0.5f, sortingOrder = -23 },
        new LayerDef { spriteName = "09_Bushes", parallax = 0.45f, sortingOrder = -22 },
        new LayerDef { spriteName = "10_Mist", parallax = 0.5f, sortingOrder = -21 },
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
            parallax.SetParallaxFactor(layer.parallax);
        }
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
