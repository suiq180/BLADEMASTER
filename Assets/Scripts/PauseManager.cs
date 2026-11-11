using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    public GameObject grayOverlayUI; // 회색조 UI 오브젝트 (Canvas Image 등)
    public GameObject pauseMenuUI;   // 2026-10-14: 재개/재시작/타이틀로 버튼 패널 (GameHudRoot가 생성·연결)

    bool isPaused = false;

    public bool IsPaused => isPaused;

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        // 2026-10-14: 인벤토리 보기(I)도 ESC로 닫히게 돼 있어서, 인벤 열린 채로 ESC 누르면 인벤 닫힘과
        // 일시정지가 같은 프레임에 같이 터짐 — 인벤이 열려있으면 그쪽 닫기를 먼저 처리하고 일시정지는 건너뜀.
        if (RunInventoryManager.Instance != null && RunInventoryManager.Instance.IsViewOpen)
            return;

        TogglePause();
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        ApplyPauseVisual();
    }

    void ApplyPauseVisual()
    {
        Time.timeScale = isPaused ? 0f : 1f;
        if (grayOverlayUI != null) grayOverlayUI.SetActive(isPaused);
        if (pauseMenuUI != null) pauseMenuUI.SetActive(isPaused);
    }

    /// <summary>일시정지 메뉴의 "재개" 버튼 전용 — 이미 일시정지 상태일 때만 동작.</summary>
    public void Resume()
    {
        if (!isPaused) return;
        isPaused = false;
        ApplyPauseVisual();
    }

    /// <summary>일시정지 메뉴의 "재시작" 버튼 — 새 런(스테이지 1, 레벨·인벤 초기화). 전투밸런스 §7.1:
    /// 이어받은 레벨 없이 스테이지 2·3을 다시 시작하지 않게. 튜토리얼 중이면 튜토리얼을 처음부터.</summary>
    public void RestartStage()
    {
        Time.timeScale = 1f;
        RunSessionState.BeginNewRun();
        SceneManager.LoadScene("GameScene");
    }

    /// <summary>일시정지 메뉴의 "타이틀로" 버튼 — 런을 포기하고 타이틀로. 죽음과 동일하게
    /// 다음 런은 레벨·인벤토리가 초기화됨(클리어 없이 중도 이탈이므로).</summary>
    public void SkipTutorial()
    {
        Time.timeScale = 1f;
        TutorialWaveController.MarkDone();
        RunSessionState.EndTutorialRun();
        SceneManager.LoadScene(TutorialWaveController.StageSelectSceneName);
    }

    public void QuitToTitle()
    {
        Time.timeScale = 1f;
        RunSessionState.MarkDied();
        SceneManager.LoadScene("TitleScene");
    }
}
