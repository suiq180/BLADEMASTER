using System.Collections;
using System.Collections.Generic;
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
    [Tooltip("1~2웨이브: 필드에 동시에 존재하는 적 상한(고정 테이블 미사용 시).")]
    public int earlyWaveMaxAlive = 3;
    [Tooltip("3웨이브 이후 동시 적 상한(고정 테이블 미사용 시).")]
    public int normalWaveMaxAlive = 4;
    [Tooltip("8웨이브 고정 몹 테이블(스켈/정예/박쥐/고블린). 스테이지 9개일 때.")]
    public bool useFixedEightWaveMonsterComposition = true;

    [System.Serializable]
    public struct WaveTimingPreset
    {
        public float spawnDelay;
        public float spawnInterval;
    }

    [Header("웨이브 타이밍 프리셋 (고정 8웨이브 테이블 미사용 시 적용)")]
    [Tooltip("1웨이브(첫 웨이브) 스폰 지연/간격.")]
    public WaveTimingPreset earlyWaveTiming = new WaveTimingPreset { spawnDelay = 0.6f, spawnInterval = 1.2f };
    [Tooltip("2~3웨이브 스폰 지연/간격.")]
    public WaveTimingPreset midWaveTiming = new WaveTimingPreset { spawnDelay = 0.2f, spawnInterval = 1.05f };
    [Tooltip("4웨이브 이후 스폰 지연/간격.")]
    public WaveTimingPreset lateWaveTiming = new WaveTimingPreset { spawnDelay = 0.2f, spawnInterval = 0.95f };
    [Tooltip("켜면 1~2웨이브는 필드에 몬스터가 동시에 1마리만 존재하도록 강제(초반 난이도 완화용).")]
    public bool forceSingleMonsterInEarlyWaves = false;

    [Header("웨이브 전환")]
    public bool autoAdvanceWave = true;
    public float firstWaveStartDelay = 0.75f;
    public float nextWaveStartDelay = 1.25f;

    [Header("UI 연결")]
    public TMP_Text stageText;
    public TMP_Text killText;
    public GameObject clearPanel;
    public TMP_Text finalClearText;
    /// <summary>2026-10-14: 클리어 패널 전체(배경+제목+버튼) 루트. finalClearText는 이 안의 통계 줄만 담당.</summary>
    public GameObject finalClearPanelRoot;

    [Header("플레이어 연결")]
    public GameObject player;

    int currentStageIndex;
    int currentKillCount;

    /// 웨이브 시작/클리어 알림(판 기록 BalanceRunLog용). 인자: 웨이브 번호(0부터), 보스 웨이브 여부, (클리어 시) 처치 수.
    public static event System.Action<int, bool> WaveStarted;
    public static event System.Action<int, bool, int> WaveCleared;
    bool stageCleared;
    bool isTransitioning;
    string campaignDisplayName = "";
    string campaignBossName = "";

    public int CurrentKillCount => currentKillCount;
    public string CampaignDisplayName => campaignDisplayName;
    /// 지금 웨이브 번호(0부터). 일시정지 런 정보 표시용.
    public int CurrentWaveIndex => currentStageIndex;
    public bool IsBossWaveNow => stages != null && IsBossWaveIndex(currentStageIndex);
    GameObject sceneBossRoot;
    BossAI sceneBossAi;
    EnragedSkeletonBossAI sceneEnragedBossAi;
    GameObject skeletonTemplate;
    List<List<MonsterSpawner.SpawnInfo>> fixedWaveSpawnLists;
    MonsterSpawner activeWaveSpawner;
    bool tutorialWaveActive;

    const float SpawnTemplatePreserveMinY = 18f;

    bool UsesFixedEightWaveTables =>
        useFixedEightWaveMonsterComposition && stages != null && stages.Length >= 9;

    void Awake()
    {
        CampaignSpawnTemplates.ResetCache();
        CacheSceneBoss();
        DeactivateSceneBoss();
        ShutdownAllSpawners();
        CacheSkeletonTemplate();
        QuarantineOffscreenTemplates();

        if (useCampaignNineWaveFlow)
            TryBuildNineWaveCampaignStages();

        if (UsesFixedEightWaveTables)
            ApplyFixedEightWaveTables();
    }

    void Start()
    {
        if (clearPanel != null)
            clearPanel.SetActive(false);
        if (finalClearPanelRoot != null)
            finalClearPanelRoot.SetActive(false);

        ResolveCampaignLabels();
        StartCoroutine(CoBeginFirstWave());
    }

    void Update()
    {
        if (!stageCleared && !isTransitioning)
            UpdateUI();

        if (stageCleared || isTransitioning)
            return;

        if (!autoAdvanceWave && Input.GetKeyDown(KeyCode.Space))
            AdvanceToNextWaveOrFinish();

        // QA용: F9로 마지막 보스 웨이브로 즉시 점프. 일반 플레이어가 실수로 누르면 런이 망가지므로
        // 스킬 테스트 샌드박스에서만 동작(2026-09-30: 일반 캠페인 HUD 안내 문구도 함께 제거).
        if (SkillTestSession.FreezeWaveProgression && Input.GetKeyDown(KeyCode.F9) && stages != null && stages.Length > 0)
            JumpToBossWave();
    }

    void JumpToBossWave()
    {
        int bossIndex = stages.Length - 1;
        if (currentStageIndex == bossIndex)
            return;

        if (WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting)
            WaveBonusManager.Instance.ForceAbortSelection();

        StopAllCoroutines();
        isTransitioning = false;
        stageCleared = false;
        currentStageIndex = bossIndex;
        StartStage(bossIndex);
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
        // GameObject.Find는 비활성 오브젝트를 못 찾는다. 씬의 Boss는 보스 웨이브 전까지
        // 비활성 상태이므로, 못 찾으면 BossAI 컴포넌트로 씬 전체를 스캔해 폴백한다.
        sceneBossRoot = GameObject.Find("Boss");

        if (sceneBossRoot == null)
        {
            foreach (BossAI candidate in Resources.FindObjectsOfTypeAll<BossAI>())
            {
                if (candidate == null)
                    continue;
                if (candidate.gameObject.scene != gameObject.scene)
                    continue;
                if (candidate.gameObject.hideFlags != HideFlags.None)
                    continue;

                sceneBossRoot = candidate.gameObject;
                sceneBossAi = candidate;
                sceneEnragedBossAi = sceneBossRoot.GetComponent<EnragedSkeletonBossAI>();
                return;
            }
        }

        if (sceneBossRoot != null)
        {
            sceneBossAi = sceneBossRoot.GetComponent<BossAI>();
            sceneEnragedBossAi = sceneBossRoot.GetComponent<EnragedSkeletonBossAI>();
        }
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

    void ApplyFixedEightWaveTables()
    {
        // 맵별 몬스터·보스 기획서 §4: 맵마다 다른 웨이브 표(튜토리얼은 맵 1 표)
        fixedWaveSpawnLists = CampaignWaveComposition.BuildFixedWaveSpawnLists(
            RunSessionState.TutorialRun ? 0 : RunSessionState.SelectedCampaignStageIndex);
        if (fixedWaveSpawnLists == null || fixedWaveSpawnLists.Count == 0)
            return;
        // 전투밸런스 §7.2: 마릿수 ×1.3, W4부터 동시 최대 +1(설정 파일 spawning)
        CampaignWaveComposition.ApplyBalanceSpawnRules(fixedWaveSpawnLists);

        int waveCount = Mathf.Min(8, stages.Length - 1, fixedWaveSpawnLists.Count);
        for (int i = 0; i < waveCount; i++)
            stages[i].requiredKills = CampaignWaveComposition.SumMaxCount(fixedWaveSpawnLists[i]);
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
        ClearFieldEnemies();

        foreach (Stage stage in stages)
        {
            if (stage.spawner != null)
                stage.spawner.SetActive(false);
        }

        bool bossWave = IsBossWaveIndex(index);
        activeWaveSpawner = null;
        tutorialWaveActive = index == 0 && !bossWave && TutorialWaveController.ShouldRun;
        if (!tutorialWaveActive)
            WaveStarted?.Invoke(index, bossWave);

        if (tutorialWaveActive)
        {
            // GATE S-3(2026-10-28): 튜토리얼 런은 1웨이브 하나로 끝까지 진행 — 스포너 없이 TutorialWaveController가
            // 적·보스를 직접 내보내고, 끝나면 스테이지 선택으로 넘긴다(웨이브 클리어 판정은 꺼 둠).
            DeactivateSceneBoss();
            campaignDisplayName = "";
            stages[index].stageName = "튜토리얼";
            TutorialWaveController.Begin(this);
        }
        else if (bossWave)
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
                activeWaveSpawner = spawner;
                if (spawner != null)
                {
                    spawner.currentWaveNumber = index + 1;
                    if (UsesFixedEightWaveTables && fixedWaveSpawnLists != null && index < fixedWaveSpawnLists.Count)
                    {
                        spawner.useWaveScaling = false;
                        spawner.spawnList = CampaignWaveComposition.CloneSpawnList(fixedWaveSpawnLists[index]);
                        stages[index].requiredKills = CampaignWaveComposition.SumMaxCount(spawner.spawnList);
                    }
                    else
                    {
                        ConfigureSpawnerForWave(spawner, index);
                        spawner.ApplyWaveFlavor(index);
                        spawner.ApplyWaveDifficulty(index);
                    }

                    spawner.ResetSpawner();
                }
            }
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveStart();

        Debug.Log($"[StageManager] {campaignDisplayName} · {stages[index].stageName}");
        UpdateUI();
    }

    void ShutdownAllSpawners()
    {
        MonsterSpawner[] spawners = FindObjectsByType<MonsterSpawner>();
        for (int i = 0; i < spawners.Length; i++)
        {
            if (spawners[i] != null)
                spawners[i].gameObject.SetActive(false);
        }
    }

    void CacheSkeletonTemplate()
    {
        if (skeletonTemplate != null)
            return;

        skeletonTemplate = CampaignSpawnTemplates.Skeleton;
    }

    // M1 fix: GameScene ships 2~3 offscreen Skeletons (y≈37) that exist only to be cloned
    // as spawn templates, but they are saved ACTIVE with gravityScale=1. On play they fall
    // into the arena, get killed by the player, and each wrongly bumps the wave kill counter
    // (처치 12/10 overshoot). Deactivate every offscreen enemy up front — SpawnMonster
    // re-activates its own clones and CampaignSpawnTemplates.FindTemplate includes inactive
    // objects, so nothing downstream breaks.
    void QuarantineOffscreenTemplates()
    {
        foreach (EnemyAI ai in FindObjectsByType<EnemyAI>(FindObjectsInactive.Include))
        {
            if (ai == null)
                continue;

            GameObject go = ai.gameObject;
            if (!go.activeSelf || go.transform.position.y < SpawnTemplatePreserveMinY)
                continue;

            if (go.TryGetComponent(out Rigidbody2D rb))
                rb.linearVelocity = Vector2.zero;
            go.SetActive(false);
        }
    }

    void ClearFieldEnemies()
    {
        foreach (EnemyAI ai in FindObjectsByType<EnemyAI>())
            TryDestroyFieldEnemy(ai != null ? ai.gameObject : null);

        foreach (EnemyDashAI dash in FindObjectsByType<EnemyDashAI>())
            TryDestroyFieldEnemy(dash != null ? dash.gameObject : null);

        foreach (EnemyRangedAI ranged in FindObjectsByType<EnemyRangedAI>())
            TryDestroyFieldEnemy(ranged != null ? ranged.gameObject : null);

        foreach (EnemyFlyingEyeAI eye in FindObjectsByType<EnemyFlyingEyeAI>())
            TryDestroyFieldEnemy(eye != null ? eye.gameObject : null);

        foreach (BossAI boss in FindObjectsByType<BossAI>())
        {
            if (boss == null || boss.gameObject == sceneBossRoot)
                continue;
            TryDestroyFieldEnemy(boss.gameObject);
        }

        foreach (BringerOfDeathBossAI bringer in FindObjectsByType<BringerOfDeathBossAI>())
            TryDestroyFieldEnemy(bringer != null ? bringer.gameObject : null);

        foreach (MapBossBase mapBoss in FindObjectsByType<MapBossBase>())
            TryDestroyFieldEnemy(mapBoss != null ? mapBoss.gameObject : null);
    }

    static void TryDestroyFieldEnemy(GameObject go)
    {
        if (go == null)
            return;
        if (go.transform.position.y >= SpawnTemplatePreserveMinY)
            return;
        Destroy(go);
    }

    void ConfigureSpawnerForWave(MonsterSpawner spawner, int waveIndex)
    {
        if (spawner == null || stages == null || waveIndex < 0 || waveIndex >= stages.Length)
            return;

        if (skeletonTemplate == null)
            CacheSkeletonTemplate();
        if (skeletonTemplate == null)
            return;

        int required = Mathf.Max(1, stages[waveIndex].requiredKills);
        int maxAlive = waveIndex <= 1 ? Mathf.Max(2, earlyWaveMaxAlive) : Mathf.Max(2, normalWaveMaxAlive);
        if (forceSingleMonsterInEarlyWaves && waveIndex <= 1)
            maxAlive = 1;

        WaveTimingPreset timing = waveIndex <= 0 ? earlyWaveTiming : waveIndex <= 2 ? midWaveTiming : lateWaveTiming;

        spawner.useWaveScaling = waveIndex >= 3;
        spawner.spawnList = new List<MonsterSpawner.SpawnInfo>
        {
            new MonsterSpawner.SpawnInfo
            {
                monsterPrefab = skeletonTemplate,
                maxCount = required,
                maxAliveCount = maxAlive,
                spawnDelay = timing.spawnDelay,
                spawnInterval = timing.spawnInterval
            }
        };
    }

    /// 맵별 몬스터·보스 기획서 §3: 맵 1 강령술사 · 맵 2 그림자 마법사 · 맵 3 대악마.
    static readonly string[] MapBossPrefabs = { "Bosses/Boss_Necromancer", "Bosses/Boss_ShadowWizard", "Bosses/Boss_Demon" };

    /// 맵 보스 프리팹을 플레이어 오른쪽에 스폰. 프리팹이 없으면 false(기존 예비 보스로 대체, 기획서 §6).
    bool TrySpawnMapBoss(int campaign)
    {
        if (campaign < 0 || campaign >= MapBossPrefabs.Length) return false;
        var prefab = Resources.Load<GameObject>(MapBossPrefabs[campaign]);
        if (prefab == null) return false;

        DeactivateSceneBoss();
        float groundY = MonsterSpawner.ResolvePlayfieldGroundY(-2.92f);
        Transform p = GameRefs.GetPlayerTransform();
        float x = p != null ? p.position.x + 6f : 6f;
        GameObject instance = Instantiate(prefab, new Vector3(x, groundY, 0f), Quaternion.identity);
        var boss = instance.GetComponent<MapBossBase>();
        CombatBalance.ApplyToBoss(boss, CombatBalance.CurrentStage);
        return true;
    }

    void PrepareBossWave()
    {
        int campaign = RunSessionState.SelectedCampaignStageIndex;
        if (TrySpawnMapBoss(campaign))
            return;

        if (campaign == CampaignBackgroundSwitcher.ForestHqCampaignIndex)
        {
            DeactivateSceneBoss();
            float groundY = MonsterSpawner.ResolvePlayfieldGroundY(-2.92f);
            GameObject template = BringerOfDeathBossFactory.CreateTemplate(new Vector3(40f, 36f, 0f), 1f);
            if (template == null)
            {
                Debug.LogWarning("[StageManager] Bringer boss template missing — fallback to scene Boss.");
                ActivateSceneBoss();
                return;
            }

            Vector3 spawnPos = new Vector3(6f, groundY, 0f);
            GameObject instance = Instantiate(template, spawnPos, Quaternion.identity);
            instance.SetActive(true);
            CombatBalance.ApplyToBoss(instance.GetComponent<BringerOfDeathBossAI>(), CombatBalance.CurrentStage);
            MonsterSpawner.AlignBossFeetToGround(instance, groundY);
            return;
        }

        ActivateSceneBoss();
    }

    void ActivateSceneBoss()
    {
        if (sceneBossRoot == null)
        {
            Debug.LogWarning("[StageManager] Boss wave but scene object 'Boss' not found.");
            return;
        }

        if (!sceneBossRoot.activeSelf)
            sceneBossRoot.SetActive(true);

        // 2026-10-14: 스테이지 1("어둠의 삼림")만 분노 페이즈·소환이 있는 EnragedSkeletonBossAI를 쓰고
        // 나머지(스테이지 0 "무너진 성벽")는 기존 단순 BossAI 유지 — 같은 스프라이트를 공유하는 두
        // "두뇌" 컴포넌트를 전환해서 새 아트 없이 보스를 차별화.
        bool useEnraged = RunSessionState.SelectedCampaignStageIndex == 1;

        if (sceneBossAi != null)
            sceneBossAi.enabled = !useEnraged;
        if (sceneEnragedBossAi != null)
            sceneEnragedBossAi.enabled = useEnraged;

        // 전투밸런스 §6.4: 켜진 AI에만 보스 수치 적용(스테이지 배율은 이미 들어간 최종값)
        if (useEnraged)
            CombatBalance.ApplyToBoss(sceneEnragedBossAi, CombatBalance.CurrentStage);
        else
            CombatBalance.ApplyToBoss(sceneBossAi, CombatBalance.CurrentStage);
    }

    /// <summary>튜토리얼용 해골 1마리를 플레이어 앞(경기장 안쪽 방향)에 소환. XP 0.
    /// <paramref name="trainingDummy"/>가 true면 이동·공격하지 않는 더미.</summary>
    public GameObject SpawnTutorialEnemy(bool trainingDummy, float extraOffset = 0f)
    {
        if (skeletonTemplate == null)
            CacheSkeletonTemplate();
        if (skeletonTemplate == null)
            return null;

        MonsterSpawner bounds = stages != null && stages.Length > 0 && stages[0].spawner != null
            ? stages[0].spawner.GetComponent<MonsterSpawner>()
            : null;
        float minX = bounds != null ? bounds.minX : -30f;
        float maxX = bounds != null ? bounds.maxX : 30f;
        float fallbackY = bounds != null ? bounds.fixedY : -2.92f;

        float px = player != null ? player.transform.position.x : 0f;
        float dir = px > (minX + maxX) * 0.5f ? -1f : 1f;
        float x = Mathf.Clamp(px + dir * (3.5f + extraOffset), minX + 1f, maxX - 1f);

        GameObject dummy = Instantiate(skeletonTemplate, new Vector3(x, fallbackY, 0f), Quaternion.identity);
        if (!dummy.activeSelf)
            dummy.SetActive(true);
        if (dummy.TryGetComponent(out EnemyAI ai))
        {
            ai.isTrainingDummy = trainingDummy;
            ai.xpReward = 0;
        }

        return dummy;
    }

    /// <summary>튜토리얼 마지막 단계: 씬 보스(무너진 성벽의 단순 BossAI)를 배율만큼 약화해 활성화.</summary>
    public BossAI SpawnTutorialBoss(float multiplier)
    {
        if (sceneBossRoot == null || sceneBossAi == null)
            return null;

        // 씬 배치 위치는 플레이어 바로 옆일 수 있어서, 경기장 안쪽으로 6유닛 떨어진 곳에 세운다.
        float px = player != null ? player.transform.position.x : 0f;
        float x = Mathf.Clamp(px + (px > 0f ? -6f : 6f), -28f, 28f);
        Vector3 pos = sceneBossRoot.transform.position;
        sceneBossRoot.transform.position = new Vector3(x, pos.y, pos.z);

        sceneBossRoot.SetActive(true);
        MonsterSpawner.AlignBossFeetToGround(sceneBossRoot, MonsterSpawner.ResolvePlayfieldGroundY(pos.y));
        sceneBossAi.enabled = true;
        if (sceneEnragedBossAi != null)
            sceneEnragedBossAi.enabled = false;
        CombatBalance.ApplyToBoss(sceneBossAi, 1);   // 새 HP(2800) 기준으로 열화
        sceneBossAi.ApplyTutorialScale(multiplier);
        return sceneBossAi;
    }

    public void NotifyMonsterUntracked(GameObject monster)
    {
        if (monster == null || stages == null)
            return;

        for (int i = 0; i < stages.Length; i++)
        {
            if (stages[i].spawner == null || !stages[i].spawner.activeInHierarchy)
                continue;

            MonsterSpawner spawner = stages[i].spawner.GetComponent<MonsterSpawner>();
            spawner?.UntrackMonster(monster);
        }
    }

    public void AddKill() => AddKill(0);

    /// <param name="xpReward">이 처치로 플레이어가 얻는 경험치. 0이면 XP 없이 처치 수만 증가.</param>
    public void AddKill(int xpReward)
    {
        // 2026-10-07 버그수정(코드 리뷰): 스테이지가 이미 클리어/전환 중일 때도 XP가 먼저
        // 들어가버려서, 클리어 직후 겹쳐 죽는 적들의 XP로 다음 판에 들어가기 전에 레벨업
        // 패널이 뜨는 등 타이밍이 어긋났다. 처치 수 증가와 동일한 조기 반환 뒤로 이동.
        if (stageCleared || isTransitioning)
            return;

        if (xpReward > 0 && !SkillTestSession.FreezeWaveProgression && !tutorialWaveActive)
            RunLevelState.AddXp(xpReward);

        currentKillCount++;
        UpdateUI();

        if (CanClearCurrentWave())
            StageClear();
    }

    bool CanClearCurrentWave()
    {
        if (tutorialWaveActive)
            return false;

        if (stages == null || currentStageIndex < 0 || currentStageIndex >= stages.Length)
            return false;

        int req = stages[currentStageIndex].requiredKills;
        if (currentKillCount < req)
            return false;

        // 2026-10-28 버그수정: 보스 웨이브는 목표 처치가 1이라, 분노 보스가 소환한 졸개 하나만 잡아도 보스가 살아 있는 채로
        // 클리어됐다. 보스 웨이브는 보스가 실제로 죽어야 클리어.
        if (IsBossWaveIndex(currentStageIndex) && IsAnyBossAlive())
            return false;

        if (activeWaveSpawner == null)
            return true;

        if (activeWaveSpawner.GetTotalAliveCount() > 0)
            return false;

        return activeWaveSpawner.IsSpawnBudgetExhausted();
    }

    bool IsAnyBossAlive()
    {
        if (sceneBossRoot != null && sceneBossRoot.activeInHierarchy)
        {
            if (sceneEnragedBossAi != null && sceneEnragedBossAi.enabled && !sceneEnragedBossAi.IsDead)
                return true;
            if (sceneBossAi != null && sceneBossAi.enabled && !sceneBossAi.IsDead)
                return true;
        }

        foreach (BringerOfDeathBossAI bringer in FindObjectsByType<BringerOfDeathBossAI>())
        {
            if (bringer != null && bringer.IsAliveForSpawner)
                return true;
        }

        foreach (MapBossBase mapBoss in FindObjectsByType<MapBossBase>())
        {
            if (mapBoss != null && mapBoss.IsAliveForSpawner)
                return true;
        }

        return false;
    }

    void StageClear()
    {
        stageCleared = true;
        WaveCleared?.Invoke(currentStageIndex, IsBossWaveIndex(currentStageIndex), currentKillCount);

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

            CampaignProgress.MarkCleared(RunSessionState.SelectedCampaignStageIndex);
            // 전투밸런스 §7.1: 한 런 = 스테이지 1→2→3. 클리어하면 레벨·인벤 유지하고 다음 스테이지를 연다.
            // 마지막 스테이지면 런 완료(다음 진입부터 새 런). 튜토리얼 런은 기록하지 않는다.
            bool runComplete = false;
            if (!RunSessionState.TutorialRun)
                runComplete = RunSessionState.RecordStageCleared(RunSessionState.SelectedCampaignStageIndex,
                    BoothMode.Enabled ? 1 : StageSelectController.CreateDefaultStages().Length,   // 부스 모드는 스테이지 1 = 런 완료
                    currentKillCount, Time.timeSinceLevelLoad);
            else
                RunSessionState.MarkCleared();

            if (finalClearText != null)
            {
                string label = string.IsNullOrEmpty(campaignDisplayName) ? "" : campaignDisplayName + "\n";
                finalClearText.text = $"{label}처치 {currentKillCount}  ·  레벨 {RunLevelState.Level}";
            }
            if (finalClearPanelRoot != null)
            {
                finalClearPanelRoot.SetActive(true);
                if (finalClearPanelRoot.TryGetComponent(out FinalClearScreen screen))
                    screen.Configure(runComplete, campaignDisplayName, currentKillCount);
            }
        }
        else if (clearPanel != null)
        {
            clearPanel.SetActive(false);
        }

        // 2026-11-04 전투밸런스 §3: 웨이브 클리어 회복을 풀피 → 최대 체력의 35%(설정 파일)로.
        if (player != null && player.TryGetComponent(out PlayerController controller))
            controller.Heal(Mathf.RoundToInt(controller.maxHealth * CombatBalanceConfig.Active.player.waveClearHealPercent));

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveClear();

        if (isFinalStage)
        {
            // 2026-10-14: 타이틀 복귀는 클리어 패널의 "타이틀로" 버튼이 직접 처리(GameHudRoot.BuildEndScreens).
            return;
        }

        // 성장 보상은 웨이브 클리어가 아니라 레벨업(RunLevelController)에서 처리한다.
        // 웨이브 클리어는 곧바로 다음 웨이브로 자동 전환.
        if (autoAdvanceWave)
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
        // 보완목록 BT-3: 부스 모드는 웨이브 5개 뒤 바로 보스
        if (BoothMode.Enabled && !RunSessionState.TutorialRun && stages.Length >= 9
            && currentStageIndex == BoothMode.NormalWaves)
            currentStageIndex = stages.Length - 1;
        if (currentStageIndex < stages.Length)
        {
            StartStage(currentStageIndex);
            return;
        }

        Debug.Log("[StageManager] Campaign run cleared. Returning to title.");
        SceneManager.LoadScene("TitleScene");
    }

    public void RefreshWaveHudTexts() { lastUiKey = long.MinValue; UpdateUI(); }

    // UI 최적화(2026-11-11): 매 프레임 문자열을 새로 만들고 처치 문구를 두 번 대입해 TMP가 매 프레임
    // 다시 레이아웃되던 것 → 표시 값이 바뀐 프레임에만 한 번에 갱신.
    long lastUiKey = long.MinValue;
    TMP_Text lastUiStageText, lastUiKillText;

    void UpdateUI()
    {
        if (stages == null || stages.Length == 0)
            return;

        int alive = activeWaveSpawner != null ? activeWaveSpawner.GetTotalAliveCount() : 0;
        int spawned = activeWaveSpawner != null ? activeWaveSpawner.GetTotalSpawnedCount() : 0;
        long key = currentStageIndex
                   | ((long)(currentKillCount & 0xFFF) << 8)
                   | ((long)(alive & 0xFF) << 20)
                   | ((long)(spawned & 0xFFF) << 28)
                   | ((long)(stages[currentStageIndex].requiredKills & 0xFFF) << 40)
                   | ((tutorialWaveActive ? 1L : 0L) << 52)
                   | ((RunSessionState.TutorialRun ? 1L : 0L) << 53);
        // HUD가 텍스트 칸을 나중에 연결·교체하면(GameHudRoot) 키가 같아도 다시 써야 함
        if (key == lastUiKey && stageText == lastUiStageText && killText == lastUiKillText) return;
        lastUiKey = key;
        lastUiStageText = stageText;
        lastUiKillText = killText;

        bool bossWave = IsBossWaveIndex(currentStageIndex);
        string waveLabel = bossWave
            ? $"보스 · {campaignBossName}"
            : stages[currentStageIndex].stageName;

        if (!string.IsNullOrEmpty(campaignDisplayName))
            waveLabel = $"{campaignDisplayName} · {waveLabel}";

        if (stageText != null)
            stageText.text = waveLabel;

        if (killText != null && tutorialWaveActive)
        {
            // 완료 직후(스테이지 선택으로 넘어가기 전 2.5초)엔 TutorialRun이 이미 꺼져 있어 안내를 지운다.
            killText.text = RunSessionState.TutorialRun ? "ESC → 튜토리얼 건너뛰기" : "";
            return;
        }

        if (killText != null)
        {
            int req = stages[currentStageIndex].requiredKills;
            int killsToGoal = Mathf.Max(0, req - currentKillCount);

            if (IsBossWaveIndex(currentStageIndex))
            {
                killText.text = $"처치 {currentKillCount}/{req}  ·  목표까지 {killsToGoal}";
                return;
            }

            int spawnLeft = activeWaveSpawner != null
                ? Mathf.Max(0, activeWaveSpawner.GetTotalMaxSpawnCount() - spawned)
                : 0;

            killText.text = spawnLeft > 0
                ? $"처치 {currentKillCount}/{req}  ·  필드 {alive}  ·  목표까지 {killsToGoal}  ·  출현대기 {spawnLeft}"
                : $"처치 {currentKillCount}/{req}  ·  필드 {alive}  ·  목표까지 {killsToGoal}";
        }
    }
}
