using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GameScene 로드 직후: 여분 스포너 차단, 적 템플릿 비활성, 입력 키를 코드 기본값으로 맞춤.
/// StageManager보다 먼저 실행되어 1웨이브 전 몬스터 러시를 막습니다.
/// </summary>
public static class GameSceneRunBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnSceneLoaded()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!HudCanvasRuntimeBootstrap.SceneWantsRuntimeHud(scene.name))
            return;

        ShutdownExtraSpawners();
        DeactivateEnemyTemplates();
        ApplyPlayerInputDefaults();
        RunInventoryState.Clear();
        RunLevelState.Clear();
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
