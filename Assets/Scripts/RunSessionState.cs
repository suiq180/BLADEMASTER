/// <summary>타이틀→스테이지 선택→게임 씬까지 이어지는 일회성 런 데이터.</summary>
public static class RunSessionState
{
    public static int SelectedCampaignStageIndex { get; private set; }

    public static void SelectCampaignStage(int index) =>
        SelectedCampaignStageIndex = index < 0 ? 0 : index;

    public static void Clear() => SelectedCampaignStageIndex = 0;
}
