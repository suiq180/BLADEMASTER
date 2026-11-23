using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GameScene 로드 직후: 여분 스포너 차단, 적 템플릿 비활성, 입력 키를 코드 기본값으로 맞춤.
/// StageManager보다 먼저 실행되어 1웨이브 전 몬스터 러시를 막습니다.
/// </summary>
public static class GameSceneRunBootstrap
{
    // 2026-10-07 버그수정(코드 리뷰): RuntimeInitializeOnLoadMethod(AfterSceneLoad)는 프로세스당
    // 딱 한 번만 호출된다 — 실제 플레이 순서(타이틀→스테이지선택→게임씬)에서는 타이틀 씬 로드 때
    // 한 번 불리고 끝나서(SceneWantsRuntimeHud가 false라 즉시 리턴) GameScene 진입 시엔 두 번 다시
    // 안 불렸다. HudCanvasRuntimeBootstrap.cs가 이미 같은 한계를 주석으로 남기고 SceneManager.sceneLoaded
    // 구독으로 우회한 것과 동일한 패턴으로 변경.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += OnSceneLoadedEvent;
        // 에디터에서 GameScene을 직접 열고 Play한 경우처럼 GameScene이 "첫 씬"인 세션도 커버.
        OnSceneLoaded(SceneManager.GetActiveScene());
    }

    static void OnSceneLoadedEvent(Scene scene, LoadSceneMode mode) => OnSceneLoaded(scene);

    static void OnSceneLoaded(Scene scene)
    {
        if (!HudCanvasRuntimeBootstrap.SceneWantsRuntimeHud(scene.name))
            return;

        ShutdownExtraSpawners();
        DeactivateEnemyTemplates();
        ApplyPlayerInputDefaults();

        // 사용자 요청(2026-09-30): 죽고 다시 시작하면 레벨·인벤토리 초기화, 클리어하고 계속하면 유지.
        // RunSessionState.MarkDied()/MarkCleared()가 세팅한 플래그를 여기서 단 한 곳에서 소비한다
        // (TitleScene 진입 경로들은 더 이상 인벤토리를 직접 비우지 않음 — 중복/조기 초기화 방지).
        bool reset = RunSessionState.ConsumePendingProgressReset();
        if (reset)
        {
            RunInventoryState.Clear();
            RunLevelState.Clear();
        }
        // 이어받는 진입이면 새 플레이어(Start)에 스킬·인벤 스탯을 다시 입힌다(2026-11-23).
        RunCarryState.OnProgressDecided(reset);

        WaveBonusManager.Ensure();
        RunInventoryManager.Ensure();
        RunLevelController.Ensure();
        CampaignBackgroundSwitcher.Apply(RunSessionState.SelectedCampaignStageIndex);
    }

    static void ShutdownExtraSpawners()
    {
        for (int i = 1; i <= 6; i++)
        {
            GameObject sp = GameObject.Find($"Spawner{i}");
            if (sp != null)
                sp.SetActive(false);
        }
    }

    static void DeactivateEnemyTemplates()
    {
        // Skeleton* 템플릿은 y≈36 오프스크린 — 비활성 시 Find/Instantiate 실패하므로 Boss만 끔.
        string[] templateNames = { "Boss" };
        for (int i = 0; i < templateNames.Length; i++)
        {
            GameObject go = GameObject.Find(templateNames[i]);
            if (go != null && go.scene.IsValid())
                go.SetActive(false);
        }
    }

    static void ApplyPlayerInputDefaults()
    {
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (pc == null)
            return;

        pc.attackKey = KeyCode.A;
        pc.jumpKey = KeyCode.Space;
    }
}
