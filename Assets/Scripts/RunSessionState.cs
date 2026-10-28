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
        SelectedCampaignStageIndex = 0;
        PendingProgressReset = true;
    }

    /// <summary>튜토리얼 종료(완료·건너뛰기). 튜토리얼에서 얻은 레벨·보상은 본 게임으로 넘기지 않는다.</summary>
    public static void EndTutorialRun()
    {
        TutorialRun = false;
        PendingProgressReset = true;
    }

    /// <summary>플레이어 사망 시 호출 — 다음 런은 레벨·인벤토리 초기화.</summary>
    public static void MarkDied() => PendingProgressReset = true;

    /// <summary>최종 스테이지 클리어 시 호출 — 다음 런은 레벨·인벤토리 유지.</summary>
    public static void MarkCleared() => PendingProgressReset = false;

    /// <summary>GameSceneRunBootstrap 전용: 초기화 여부를 소비하고, 다음 런은 기본값(초기화)으로 되돌린다.</summary>
    public static bool ConsumePendingProgressReset()
    {
        bool value = PendingProgressReset;
        PendingProgressReset = true;
        return value;
    }
}
