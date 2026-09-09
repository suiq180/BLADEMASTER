using System;
using UnityEngine;

/// <summary>
/// 한 판 동안의 플레이어 레벨·경험치. 적 처치 XP가 쌓여 레벨업하면 3택1 보상을 준다.
/// RunSessionState / RunInventoryState 와 같은 정적 런 상태 패턴. 판 시작 시 Clear().
/// </summary>
public static class RunLevelState
{
    /// <summary>HUD 갱신용(XP 바·레벨 표시).</summary>
    public static event Action Changed;

    /// <summary>레벨업 1회 이상 발생 시 최종 레벨과 함께 1번 호출. 연속 레벨업은 PendingLevelUps 큐로 소비.</summary>
    public static event Action<int> LeveledUp;

    // 4주차 밸런스에서 튜닝할 곡선 파라미터. 필요 XP = BaseXp * level^Exponent.
    const int BaseXp = 20;
    const float Exponent = 1.35f;

    public static int Level { get; private set; } = 1;
    public static int XpIntoLevel { get; private set; }
    public static int XpToNext { get; private set; } = XpForLevel(1);
    public static int PendingLevelUps { get; private set; }

    public static float Progress01 =>
        XpToNext <= 0 ? 0f : Mathf.Clamp01((float)XpIntoLevel / XpToNext);

    /// <summary>도메인 리로드(에디터 Play 재진입) 시 초기화. GameRefs 패턴.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        Level = 1;
        XpIntoLevel = 0;
        XpToNext = XpForLevel(1);
        PendingLevelUps = 0;
        Changed = null;
        LeveledUp = null;
    }

    static int XpForLevel(int level) =>
        Mathf.Max(1, Mathf.RoundToInt(BaseXp * Mathf.Pow(Mathf.Max(1, level), Exponent)));

    public static void AddXp(int amount)
    {
        if (amount <= 0)
            return;

        XpIntoLevel += amount;

        bool leveled = false;
        while (XpIntoLevel >= XpToNext)
        {
            XpIntoLevel -= XpToNext;
            Level++;
            PendingLevelUps++;
            XpToNext = XpForLevel(Level);
            leveled = true;
        }

        Changed?.Invoke();

        if (leveled)
            LeveledUp?.Invoke(Level);
    }

    public static bool TryConsumePendingLevelUp()
    {
        if (PendingLevelUps <= 0)
            return false;

        PendingLevelUps--;
        return true;
    }

    public static void Clear()
    {
        Level = 1;
        XpIntoLevel = 0;
        XpToNext = XpForLevel(1);
        PendingLevelUps = 0;
        Changed?.Invoke();
    }
}
