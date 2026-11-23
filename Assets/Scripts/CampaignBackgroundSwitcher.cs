using UnityEngine;

/// <summary>캠페인 스테이지별 GameScene 배경 전환.</summary>
public static class CampaignBackgroundSwitcher
{
    public const int DarkForestCampaignIndex = 1;
    public const int ForestHqCampaignIndex = 2;

    static readonly Color DefaultCameraBg = new Color(0.19215687f, 0.3019608f, 0.4745098f, 0f);
    static readonly Color DarkForestCameraBg = new Color(0.06f, 0.08f, 0.12f, 1f);
    static readonly Color ForestHqCameraBg = new Color(0.12f, 0.14f, 0.18f, 1f);

    public static void Apply(int campaignStageIndex)
    {
        bool useDefault = campaignStageIndex != DarkForestCampaignIndex &&
                          campaignStageIndex != ForestHqCampaignIndex;

        SetDefaultMapRootsActive(useDefault);
        DarkForestParallaxBackground.SetActive(campaignStageIndex == DarkForestCampaignIndex);
        DarkForestGroundVisual.SetActive(campaignStageIndex == DarkForestCampaignIndex);
        // 맵 3(사신의 숲)은 전용 바닥 그림이 없어 씬의 흰 Ground 네모가 그대로 보였음(2026-11-23).
        HqForestGroundVisual.SetActive(campaignStageIndex == ForestHqCampaignIndex);
        HqForestParallaxBackground.SetActive(campaignStageIndex == ForestHqCampaignIndex);

        if (Camera.main != null)
        {
            Camera.main.backgroundColor = campaignStageIndex switch
            {
                DarkForestCampaignIndex => DarkForestCameraBg,
                ForestHqCampaignIndex => ForestHqCameraBg,
                _ => DefaultCameraBg
            };
        }
    }

    static void SetDefaultMapRootsActive(bool active)
    {
        SetRootActive("map", active);
        SetRootActive("map (1)", active);
        SetRootActive("map (2)", active);
    }

    static void SetRootActive(string objectName, bool active)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null)
            go.SetActive(active);
    }
}
