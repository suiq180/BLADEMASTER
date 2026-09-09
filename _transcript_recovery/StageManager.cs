using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[System.Serializable]
public class Stage
{
    public string stageName;
    public GameObject spawner;
    public int requiredKills;
}

/// <summary>웨이브 진행·처치 카운트·캠페인 HUD. 씬에 박힌 Boss는 보스 웨이브에서만 활성화.</summary>
public class StageManager : MonoBehaviour
{
    [Header("스테이지 구성")]
    public Stage[] stages;

    [Header("캠페인 (스테이지 선택 → GameScene)")]
    [Tooltip("켜면 8웨이브+보스(9)로 재구성하고 캠페인 이름을 HUD에 표시합니다.")]
    public bool useCampaignNineWaveFlow = true;
    [Tooltip("1웨이브 기본 처치 수(이후 웨이브는 +1씩 증가).")]
    public int campaignFirstWaveKills = 5;

    [Header("웨이브 전환")]
    public bool autoAdvanceWave = true;
    public float firstWaveStartDelay = 0.75f;
    public float nextWaveStartDelay = 1.25f;

    [Header("UI 연결")]
    public TMP_Text stageText;
    public TMP_Text killText;
    public GameObject clearPanel;
    public TMP_Text finalClearText;

    [Header("플레이어 연결")]
    public GameObject player;

    int currentStageIndex;
    int currentKillCount;
    bool stageCleared;
    bool isTransitioning;
    string campaignDisplayName = "";
    string campaignBossName = "";
    GameObject sceneBossRoot;
    BossAI sceneBossAi;

    void Awake()
    {
        CacheSceneBoss();
        DeactivateSceneBoss();

        if (useCampaignNineWaveFlow)
            TryBuildNineWaveCampaignStages();
    }

    void Start()
    {
        if (clearPanel != null)
            clearPanel.SetActive(false);
        if (finalClearText != null)
            finalClearText.gameObject.SetActive(false);

        ResolveCampaignLabels();
        StartCoroutine(CoBeginFirstWave());
    }

    void Update()
    {
        if (!stageCleared || isTransitioning)
            return;

        if (autoAdvanceWave)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
            AdvanceToNextWaveOrFinish();
    }

    IEnumerator CoBeginFirstWave()
    {
        isTransitioning = true;
        yield return new WaitForSeconds(Mathf.Max(0f, firstWaveStartDelay));
        isTransitioning = false;
        StartStage(currentStageIndex);
    }

    void CacheSceneBoss()
    {
        sceneBossRoot = GameObject.Find("Boss");
        if (sceneBossRoot != null)
            sceneBossAi = sceneBossRoot.GetComponent<BossAI>();
    }

    void DeactivateSceneBoss()
    {
        if (sceneBossRoot != null)
            sceneBossRoot.SetActive(false);
    }

    void TryBuildNineWaveCampaignStages()
    {
        GameObject sp1 = GameObject.Find("Spawner1");
        if (sp1 == null)
            return;

        GameObject spBoss = GameObject.Find("Spawner6");
        if (spBoss == null)
            spBoss = sp1;

        var built = new Stage[9];
        for (int i = 0; i < 8; i++)
        {
            built[i] = new Stage
            {
                stageName = $"웨이브 {i + 1}",
                spawner = sp1,
                requiredKills = Mathf.Max(1, campaignFirstWaveKills + i)
            };
        }

        built[8] = new Stage
        {
            stageName = "보스",
            spawner = spBoss,
            requiredKills = 1
        };

        stages = built;
    }

    void ResolveCampaignLabels()
    {
        CampaignStageDefinition[] defs = StageSelectController.CreateDefaultStages();
        int idx = Mathf.Clamp(RunSessionState.SelectedCampaignStageIndex, 0, defs.Length - 1);
        campaignDisplayName = defs[idx].displayName;
        campaignBossName = defs[idx].bossDisplayName;
    }

    bool IsBossWaveIndex(int index) =>
        stages != null && stages.Length > 0 && index == stages.Length - 1;

    void StartStage(int index)
    {
        if (stages == null || stages.Length == 0 || index < 0 || index >= stages.Length)
        {
            Debug.LogWarning("[StageManager] Invalid stage config.");
            return;
        }

        currentKillCount = 0;
        stageCleared = false;

        foreach (Stage stage in stages)
        {
            if (stage.spawner != null)
                stage.spawner.SetActive(false);
        }

        bool bossWave = IsBossWaveIndex(index);

        if (bossWave)
        {
            PrepareBossWave();
        }
        else
        {
            DeactivateSceneBoss();
            if (stages[index].spawner != null)
            {
                stages[index].spawner.SetActive(true);
                MonsterSpawner spawner = stages[index].spawner.GetComponent<MonsterSpawner>();
                if (spawner != null)
                {
                    spawner.ApplyWaveFlavor(index);
                    spawner.ApplyWaveDifficulty(index);
                    spawner.ResetSpawner();
                }
            }
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveStart();

        Debug.Log($"[StageManager] {campaignDisplayName} · {stages[index].stageName}");
        UpdateUI();
    }

    void PrepareBossWave()
    {
        DeactivateSceneBoss();

        if (stages != null && stages.Length > 0)
        {
            Stage bossStage = stages[stages.Length - 1];
            if (bossStage.spawner != null)
            {
                bossStage.spawner.SetActive(true);
                MonsterSpawner spawner = bossStage.spawner.GetComponent<MonsterSpawner>();
                if (spawner != null)
                {
                    spawner.spawnList?.Clear();
                    spawner.ResetSpawner();
                }
            }
        }

        if (sceneBossRoot != null)
        {
            sceneBossRoot.SetActive(true);
            if (sceneBossAi != null)
                sceneBossAi.enabled = true;
        }
    }

    public void AddKill()
    {
        if (stageCleared || isTransitioning)
            return;

        currentKillCount++;
        UpdateUI();

        if (currentKillCount >= stages[currentStageIndex].requiredKills)
            StageClear();
    }

    void StageClear()
    {
        stageCleared = true;

        foreach (Stage stage in stages)
        {
            if (stage.spawner != null)
                stage.spawner.SetActive(false);
        }

        DeactivateSceneBoss();

        bool isFinalStage = currentStageIndex >= stages.Length - 1;

        if (isFinalStage)
        {
            if (clearPanel != null)
                clearPanel.SetActive(false);
            if (finalClearText != null)
                finalClearText.gameObject.SetActive(true);
        }
        else if (clearPanel != null)
        {
            clearPanel.SetActive(false);
            if (finalClearText != null)
                finalClearText.gameObject.SetActive(false);
        }

        if (player != null && player.TryGetComponent(out PlayerController controller))
            controller.HealToFull();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveClear();

        if (autoAdvanceWave && !isFinalStage)
            StartCoroutine(CoAutoAdvanceWave());
    }

    IEnumerator CoAutoAdvanceWave()
    {
        isTransitioning = true;
        yield return new WaitForSeconds(Mathf.Max(0f, nextWaveStartDelay));
        isTransitioning = false;
        AdvanceToNextWaveOrFinish();
    }

    void AdvanceToNextWaveOrFinish()
    {
        if (clearPanel != null)
            clearPanel.SetActive(false);

        currentStageIndex++;
        if (currentStageIndex < stages.Length)
        {
            StartStage(currentStageIndex);
            return;
        }

        Debug.Log("[StageManager] Campaign run cleared. Returning to title.");
        SceneManager.LoadScene("TitleScene");
    }

    public void RefreshWaveHudTexts() => UpdateUI();

    void UpdateUI()
    {
        if (stages == null || stages.Length == 0)
            return;

        bool bossWave = IsBossWaveIndex(currentStageIndex);
        string waveLabel = bossWave
            ? $"보스 · {campaignBossName}"
            : stages[currentStageIndex].stageName;

        if (!string.IsNullOrEmpty(campaignDisplayName))
            waveLabel = $"{campaignDisplayName} · {waveLabel}";

        if (stageText != null)
            stageText.text = waveLabel;

        if (killText != null)
            killText.text = $"{currentKillCount}/{stages[currentStageIndex].requiredKills}";
    }
}
