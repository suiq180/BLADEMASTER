using System;
using System.Collections.Generic;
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

    // 필요 XP = base × level^exponent. 값은 CombatBalanceConfig.xp(전투밸런스 기획서 §7: 15 × L^1.2).

    public static int Level { get; private set; } = 1;
    public static int XpIntoLevel { get; private set; }
    // 정적 초기화에서는 에셋을 읽지 않는다(ResetOnLoad·Clear에서 설정값으로 다시 계산).
    public static int XpToNext { get; private set; } = 15;

    // 2026-10-07 버그수정(코드 리뷰): 그냥 개수(int)만 세면 한 번의 AddXp로 여러 레벨을 뛸 때
    // (예: 보스 처치) 큐에 쌓인 보상 패널들이 전부 "현재(=최종) 레벨"을 읽어가서 레벨2/3 전용
    // 화면을 건너뛰고 레벨4+ 화면만 반복 표시되는 버그가 있었다. 각 레벨업이 "몇 레벨이 됐을 때"
    // 발생한 건지 큐에 직접 담아 패널마다 자기 레벨을 정확히 받도록 수정.
    static readonly Queue<int> pendingLevelUpLevels = new Queue<int>();
    public static int PendingLevelUps => pendingLevelUpLevels.Count;

    public static float Progress01 =>
        XpToNext <= 0 ? 0f : Mathf.Clamp01((float)XpIntoLevel / XpToNext);

    /// <summary>도메인 리로드(에디터 Play 재진입) 시 초기화. GameRefs 패턴.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        Level = 1;
        XpIntoLevel = 0;
        XpToNext = XpForLevel(1);
        pendingLevelUpLevels.Clear();
        Changed = null;
        LeveledUp = null;
    }

    static int XpForLevel(int level)
    {
        var c = CombatBalanceConfig.Active.xp;
        return Mathf.Max(1, Mathf.RoundToInt(c.baseXp * Mathf.Pow(Mathf.Max(1, level), c.exponent)));
    }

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
            pendingLevelUpLevels.Enqueue(Level);
            XpToNext = XpForLevel(Level);
            leveled = true;
        }

        Changed?.Invoke();

        if (leveled)
            LeveledUp?.Invoke(Level);
    }

    /// <summary>대기 중인 레벨업 1건을 꺼낸다. <paramref name="level"/>에 그 레벨업이 도달시킨
    /// 정확한 레벨이 담긴다(최종 레벨이 아님 — 다중 레벨업 시 패널마다 다른 값).</summary>
    public static bool TryConsumePendingLevelUp(out int level)
    {
        if (pendingLevelUpLevels.Count <= 0)
        {
            level = 0;
            return false;
        }

        level = pendingLevelUpLevels.Dequeue();
        return true;
    }

    public static void Clear()
    {
        Level = 1;
        XpIntoLevel = 0;
        XpToNext = XpForLevel(1);
        pendingLevelUpLevels.Clear();
        Changed?.Invoke();
    }
}
