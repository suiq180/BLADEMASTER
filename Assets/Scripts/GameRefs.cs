using UnityEngine;

public static class GameRefs
{
    static Transform cachedPlayerTransform;
    static StageManager cachedStageManager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        cachedPlayerTransform = null;
        cachedStageManager = null;
    }

    public static Transform GetPlayerTransform()
    {
        if (cachedPlayerTransform != null) return cachedPlayerTransform;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            cachedPlayerTransform = player.transform;

        return cachedPlayerTransform;
    }

    public static StageManager GetStageManager()
    {
        if (cachedStageManager != null) return cachedStageManager;

        cachedStageManager = Object.FindAnyObjectByType<StageManager>();
        return cachedStageManager;
    }
}
