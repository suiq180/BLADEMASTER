using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Bringer Of Death 패키지 에셋 로드(에디터 경로 + Resources 폴백).</summary>
public static class BringerOfDeathBossUtil
{
    public const string ControllerAssetPath = "Assets/Bringer Of Death/Animation/Bringer Of Death.controller";
    public const string SpriteSheetPath = "Assets/Bringer Of Death/Sprite Sheet/Bringer-of-Death-SpritSheet.png";
    public const string ResourcesControllerPath = "BM/BringerOfDeathController";

    public static RuntimeAnimatorController LoadAnimatorController()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            var editorAsset = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerAssetPath);
            if (editorAsset != null)
                return editorAsset;
        }
        else
        {
            var playAsset = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerAssetPath);
            if (playAsset != null)
                return playAsset;
        }
#endif
        return Resources.Load<RuntimeAnimatorController>(ResourcesControllerPath);
    }

    public static Sprite LoadIdleSprite()
    {
#if UNITY_EDITOR
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SpriteSheetPath);
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is Sprite sprite)
                return sprite;
        }
#endif
        Sprite[] sprites = Resources.LoadAll<Sprite>("BM/BringerOfDeathSprites");
        if (sprites != null && sprites.Length > 0)
            return sprites[0];
        return null;
    }
}
