using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleSceneLoader : MonoBehaviour
{
    [Header("스테이지 선택 씬(비우면 바로 게임)")]
    public string stageSelectSceneName = "StageSelectScene";

    [Header("스테이지 선택 없이 바로 갈 게임 씬")]
    public string gameSceneName = "GameScene";

    void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        RunSessionState.Clear();
        RunInventoryState.Clear();
        if (WaveBonusManager.Instance != null)
            WaveBonusManager.Instance.ForceAbortSelection();

        if (!string.IsNullOrWhiteSpace(stageSelectSceneName))
            SceneManager.LoadScene(stageSelectSceneName);
        else
            SceneManager.LoadScene(gameSceneName);
    }
}
