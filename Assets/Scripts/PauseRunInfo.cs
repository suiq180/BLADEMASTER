using TMPro;
using UnityEngine;

/// 보완목록 UI-10: 일시정지 메뉴가 열릴 때 지금 런 정보를 한 줄로 보여 줌.
/// 예: "무너진 성벽 · 웨이브 5 / 8 · Lv 7 · 3:42"
public class PauseRunInfo : MonoBehaviour
{
    public TMP_Text label;

    void OnEnable()
    {
        if (label == null) return;

        if (RunSessionState.TutorialRun)
        {
            label.text = $"튜토리얼 · Lv {RunLevelState.Level}";
            return;
        }

        StageManager stage = GameRefs.GetStageManager();
        string map = stage != null && !string.IsNullOrEmpty(stage.CampaignDisplayName)
            ? stage.CampaignDisplayName
            : $"스테이지 {RunSessionState.SelectedCampaignStageIndex + 1}";
        string wave = stage == null ? ""
            : stage.IsBossWaveNow ? " · 보스전"
            : $" · 웨이브 {stage.CurrentWaveIndex + 1} / {BoothMode.NormalWaveCount}";

        // 런 합계(앞 스테이지들) + 지금 스테이지 진행 시간
        int sec = Mathf.FloorToInt(RunSessionState.RunPlaySeconds + Time.timeSinceLevelLoad);
        label.text = $"{map}{wave} · Lv {RunLevelState.Level} · {sec / 60}:{sec % 60:00}";
    }
}
