using UnityEngine;

/// <summary>캠페인 스테이지 클리어 기록(PlayerPrefs). 재플레이 가능.</summary>
public static class CampaignProgress
{
    const string PrefKeyClearedMask = "BM_CampaignClearedMask";

    public static bool IsCleared(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= 31)
            return false;
        int mask = PlayerPrefs.GetInt(PrefKeyClearedMask, 0);
        return (mask & (1 << stageIndex)) != 0;
    }

    public static void MarkCleared(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= 31)
            return;
        int mask = PlayerPrefs.GetInt(PrefKeyClearedMask, 0);
        mask |= 1 << stageIndex;
        PlayerPrefs.SetInt(PrefKeyClearedMask, mask);
        PlayerPrefs.Save();
    }
}
