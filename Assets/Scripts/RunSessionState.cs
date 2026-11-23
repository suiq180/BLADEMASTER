using UnityEngine;

/// <summary>타이틀→스테이지 선택→게임 씬까지 이어지는 일회성 런 데이터.</summary>
public static class RunSessionState
{
    public static int SelectedCampaignStageIndex { get; private set; }

    /// <summary>
    /// true면 다음 GameScene 진입 시 레벨·인벤토리를 초기화한다(죽고 다시 시작). false면 유지한다(클리어 후 계속).
    /// 기본값 true — 명시적으로 <see cref="MarkCleared"/>가 호출되지 않는 한(직접 중도 이탈 등) 항상 초기화.
    /// <see cref="Clear"/>는 이 플래그를 건드리지 않는다 — 죽음/클리어 판정과 스테이지 인덱스 리셋은 별개 관심사.
    /// </summary>
    public static bool PendingProgressReset { get; private set; } = true;

    public static void SelectCampaignStage(int index) =>
        SelectedCampaignStageIndex = index < 0 ? 0 : index;

    public static void Clear() => SelectedCampaignStageIndex = 0;

    /// <summary>이번 GameScene 진입이 튜토리얼 런인지(2026-10-28). 타이틀(첫 실행)·스테이지 선택의 "튜토리얼" 버튼이 켜고,
    /// 튜토리얼 완료·건너뛰기가 끈다. 튜토리얼 중 죽거나 재시작해도 켜진 채라 다시 튜토리얼로 들어간다.</summary>
    public static bool TutorialRun { get; private set; }

    /// <summary>튜토리얼 런 시작 준비 — 스테이지 0 배경, 레벨·인벤토리 초기화.</summary>
    public static void BeginTutorialRun()
    {
        TutorialRun = true;
        ResetRunProgress();
        SelectedCampaignStageIndex = 0;
        PendingProgressReset = true;
    }

    /// <summary>튜토리얼 종료(완료·건너뛰기). 튜토리얼에서 얻은 레벨·보상은 본 게임으로 넘기지 않는다.</summary>
    public static void EndTutorialRun()
    {
        TutorialRun = false;
        PendingProgressReset = true;
    }

    /// <summary>플레이어 사망·런 포기 시 호출 — 다음 런은 레벨·인벤토리·스테이지 해금 초기화(스테이지 1부터).</summary>
    public static void MarkDied()
    {
        PendingProgressReset = true;
        ResetRunProgress();
        // "인벤토리 칸 +1"로 늘린 칸은 런 단위 — 죽거나 새 런이면 기본 5칸으로(2026-11-23).
        // 스테이지 클리어(MarkCleared)는 진행을 이어받으므로 유지.
        RunInventoryState.ResetSlotCapacity();
    }

    /// <summary>스테이지 클리어 시 호출 — 레벨·인벤토리 유지하고 다음 스테이지를 연다.</summary>
    public static void MarkCleared() => PendingProgressReset = false;

    // ───────── 한 런 = 스테이지 1 → 2 → 3 (전투밸런스 기획서 §7.1) ─────────
    // 메모리에만 둔다(게임을 껐다 켜면 새 런). 스킬 테스트 씬은 이 값을 쓰지 않는다.

    /// <summary>이번 런에서 지금 고를 수 있는 스테이지(0부터). 깬 스테이지는 다시 못 고르고, 이후 스테이지는 잠김.</summary>
    public static int NextStageIndex { get; private set; }

    /// <summary>이번 런에서 깬 스테이지들의 처치 수·플레이 시간 합(런 완료 화면용).</summary>
    public static int RunKills { get; private set; }
    public static float RunPlaySeconds { get; private set; }

    public static bool IsStageSelectable(int index) => DebugUnlockAllStages || index == NextStageIndex;
    public static bool IsStageClearedThisRun(int index) => !DebugUnlockAllStages && index < NextStageIndex;

    /// <summary>테스트용(2026-11-23): 순서 해금을 무시하고 모든 스테이지를 고를 수 있게 한다.
    /// 스테이지 선택 화면에서 F9로 켜고 끈다(에디터·개발 빌드에서만 키가 동작). 게임을 껐다 켜면 꺼짐.</summary>
    public static bool DebugUnlockAllStages { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetDebugOnLoad() => DebugUnlockAllStages = false;

    /// <summary>스테이지 클리어 기록. 마지막 스테이지면 true(런 완료) — 기록은 남기고 다음 진입부터 새 런.</summary>
    public static bool RecordStageCleared(int stageIndex, int stageCount, int kills, float playSeconds)
    {
        RunKills += Mathf.Max(0, kills);
        RunPlaySeconds += Mathf.Max(0f, playSeconds);
        bool runComplete = stageIndex >= stageCount - 1;
        if (runComplete)
        {
            // 런 완료: 다음 런은 스테이지 1부터, 레벨·인벤 초기화. 처치·시간 합은 완료 화면이 읽은 뒤 새 런 시작 때 지움.
            NextStageIndex = 0;
            PendingProgressReset = true;
            runCompletePendingStatsReset = true;
        }
        else
        {
            NextStageIndex = Mathf.Max(NextStageIndex, stageIndex + 1);
            PendingProgressReset = false;
        }
        return runComplete;
    }

    static bool runCompletePendingStatsReset;

    /// <summary>스테이지 선택에서 런을 시작할 때 — 런 완료 직후라면 지난 런의 합계를 지운다.</summary>
    public static void OnStageRunStarting()
    {
        if (!runCompletePendingStatsReset) return;
        runCompletePendingStatsReset = false;
        RunKills = 0;
        RunPlaySeconds = 0f;
    }

    /// <summary>새 런(스테이지 1)으로 — 게임오버 "다시하기"·일시정지 "재시작"용.</summary>
    public static void BeginNewRun()
    {
        MarkDied();
        SelectedCampaignStageIndex = 0;
    }

    static void ResetRunProgress()
    {
        NextStageIndex = 0;
        RunKills = 0;
        RunPlaySeconds = 0f;
        runCompletePendingStatsReset = false;
    }

    /// <summary>GameSceneRunBootstrap 전용: 초기화 여부를 소비하고, 다음 런은 기본값(초기화)으로 되돌린다.</summary>
    public static bool ConsumePendingProgressReset()
    {
        bool value = PendingProgressReset;
        PendingProgressReset = true;
        return value;
    }
}
