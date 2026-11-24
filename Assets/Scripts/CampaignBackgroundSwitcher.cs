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
        // 2026-11-24 버그수정: 위 두 바닥 그림은 꺼질 때 씬의 흰 Ground를 다시 켜서, 맵 2에서 HqForestGroundVisual(꺼짐)이
        // 흰 바닥을 되살렸다. 흰 바닥은 맵 1(기본)에서만 보이게 여기서 마지막에 정한다.
        SetSceneGroundVisible(useDefault);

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

    static void SetSceneGroundVisible(bool visible)
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground != null && ground.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = visible;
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
