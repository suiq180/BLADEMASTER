using UnityEngine;

/// <summary>
/// RunLevelState.LeveledUp 을 받아 레벨업마다 WaveBonusManager 의 3택1 보상 패널을 띄운다.
/// 연속 레벨업(보스 처치 등)은 이전 선택 완료 콜백에서 다음 것을 이어 띄워 순차 처리.
/// GameSceneRunBootstrap 에서 Ensure() 로 생성. WaveBonusManager 와 같은 DontDestroyOnLoad 싱글턴 패턴.
/// </summary>
public class RunLevelController : MonoBehaviour
{
    public static RunLevelController Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        RunLevelState.LeveledUp += OnLeveledUp;
    }

    void OnDisable()
    {
        RunLevelState.LeveledUp -= OnLeveledUp;
    }

    public static RunLevelController Ensure()
    {
        if (Instance != null)
            return Instance;

        var go = new GameObject("[RunLevelController]");
        return go.AddComponent<RunLevelController>();
    }

    bool introPlaying;

    void OnLeveledUp(int newLevel)
    {
        // 보완목록 FX-6: 패널을 바로 띄우지 않고 빛기둥·"LEVEL UP"을 0.55초 보여 준 뒤 3택.
        // 연속 레벨업은 첫 번째에만 연출하고, 나머지는 기존처럼 선택 완료 콜백에서 이어 띄움.
        if (SkillTestSession.FreezeWaveProgression || introPlaying) return;
        if (WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting) return;
        StartCoroutine(IntroThenShow());
    }

    System.Collections.IEnumerator IntroThenShow()
    {
        introPlaying = true;
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) LevelUpFx.Play(pc.transform);
        yield return new WaitForSecondsRealtime(LevelUpFx.Duration);
        introPlaying = false;
        TryShowNext();
    }

    void TryShowNext()
    {
        if (SkillTestSession.FreezeWaveProgression)
            return;

        // 이미 보상 선택 중이면 그 선택의 완료 콜백(TryShowNext)이 다음 것을 이어 띄운다.
        if (WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting)
            return;

        if (!RunLevelState.TryConsumePendingLevelUp(out int levelForThisPanel))
            return;

        PlayerController pc = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        PlayerDualSkillsGH bladeStorm = pc != null ? pc.GetComponent<PlayerDualSkillsGH>() : null;

        WaveBonusManager.Ensure().BeginLevelUpSelection(pc, bladeStorm, levelForThisPanel, TryShowNext);
    }
}
