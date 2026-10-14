using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 스킬 테스트(SkillTestEntry) 샌드박스 전용 디버그 도구. F5=스탯 조절, F6=몬스터 소환.
/// 실제 게임 플레이(SkillTestSession.FreezeWaveProgression == false)에서는 절대 생성되지 않음.
/// </summary>
public class SkillTestDebugTools : MonoBehaviour
{
    const float StatPanelW = 360f;
    const float MonsterPanelW = 320f;

    [Tooltip("2026-10-07: 4K 등 고해상도에서 OnGUI가 너무 작게 보인다는 피드백 — PlayerStatsOverlay와 동일한 GUI.matrix 확대 적용.")]
    [Range(1f, 4f)] public float uiScale = 2.4f;

    PlayerController player;
    bool showStatPanel;
    bool showMonsterPanel;
    GUIStyle panelStyle;
    GUIStyle titleStyle;
    GUIStyle labelStyle;
    GUIStyle buttonStyle;
    bool stylesReady;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded += (scene, mode) => EnsureExists();
        EnsureExists();
    }

    static void EnsureExists()
    {
        if (!SkillTestSession.FreezeWaveProgression)
            return;
        if (FindAnyObjectByType<SkillTestDebugTools>() != null)
            return;

        new GameObject("[SkillTestDebugTools]").AddComponent<SkillTestDebugTools>();
    }

    void Update()
    {
        if (!SkillTestSession.FreezeWaveProgression)
        {
            Destroy(gameObject);
            return;
        }

        if (player == null)
            player = FindAnyObjectByType<PlayerController>();

        if (Input.GetKeyDown(KeyCode.F5)) showStatPanel = !showStatPanel;
        if (Input.GetKeyDown(KeyCode.F6)) showMonsterPanel = !showMonsterPanel;
    }

    void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        Texture2D bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.04f, 0.05f, 0.08f, 0.92f));
        bg.Apply();

        panelStyle = new GUIStyle(GUI.skin.box) { normal = { background = bg } };
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.55f, 0.95f, 1f) } };
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, normal = { textColor = Color.white } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 17 };
    }

    void OnGUI()
    {
        if (!showStatPanel && !showMonsterPanel) return;
        EnsureStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        float s = Mathf.Max(1f, uiScale);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        DrawPanels();

        GUI.matrix = oldMatrix;
    }

    void DrawPanels()
    {
        float x = 16f;
        if (showStatPanel)
        {
            DrawStatPanel(x, 16f);
            x += StatPanelW + 12f;
        }
        if (showMonsterPanel)
            DrawMonsterPanel(x, 16f);
    }

    // ───────── 스탯 패널 ─────────

    Vector2 statScrollPos;
    const float StatPanelH = 620f;

    /// <summary>2026-10-14 버그수정: 스탯이 늘어나면서(스태미나 소모감소 추가 등) 고정 높이 밖으로
    /// 마지막 줄(-/+ 버튼)이 잘려서 안 보이던 문제 — 스크롤뷰로 바꿔서 앞으로 스탯이 더 늘어도
    /// 다시 안 잘리게 함.</summary>
    void DrawStatPanel(float x, float y)
    {
        GUILayout.BeginArea(new Rect(x, y, StatPanelW, StatPanelH), panelStyle);
        GUILayout.Space(6f);
        GUILayout.Label("스탯 치트 (F5로 닫기)", titleStyle);

        if (player == null)
        {
            GUILayout.Label("플레이어 연결 중…", labelStyle);
            GUILayout.EndArea();
            return;
        }

        statScrollPos = GUILayout.BeginScrollView(statScrollPos, GUILayout.Width(StatPanelW - 4f), GUILayout.Height(StatPanelH - 44f));

        GUILayout.Label($"체력 {player.CurrentHealth}/{player.maxHealth}", labelStyle);
        StatRow("최대 체력 20", () => player.IncreaseMaxHealth(20), () => player.IncreaseMaxHealth(-20));
        if (GUILayout.Button("풀피", buttonStyle)) player.HealToFull();

        GUILayout.Space(6f);
        GUILayout.Label($"스태미나 {player.CurrentStamina:0}/{player.MaxStamina:0}", labelStyle);
        StatRow("최대 스태미나 15", () => player.IncreaseMaxStamina(15f), () => player.IncreaseMaxStamina(-15f));
        if (GUILayout.Button("풀스태미나", buttonStyle)) player.RefillStamina();

        GUILayout.Space(6f);
        GUILayout.Label($"이동속도 {player.moveSpeed:0.00}", labelStyle);
        StatRow("이동속도 ×1.05", () => player.moveSpeed *= 1.05f, () => player.moveSpeed /= 1.05f);

        GUILayout.Space(6f);
        GUILayout.Label($"평타 데미지 {player.attackDamage}", labelStyle);
        StatRow("평타 데미지 5", () => player.attackDamage += 5, () => player.attackDamage = Mathf.Max(1, player.attackDamage - 5));

        GUILayout.Space(6f);
        GUILayout.Label($"공격속도+ {player.AttackSpeedBonusPercent:0.#}%", labelStyle);
        StatRow("공격속도 5%p", () => player.AddAttackSpeedBonusPercent(5f), () => player.AddAttackSpeedBonusPercent(-5f));

        GUILayout.Space(6f);
        GUILayout.Label($"초당 체력회복 {player.HpRegenPerSecond:0.#}", labelStyle);
        StatRow("초당 회복 1", () => player.AddHpRegenPerSecond(1f), () => player.AddHpRegenPerSecond(-1f));

        GUILayout.Space(6f);
        GUILayout.Label($"피해흡수 {player.FlatDamageAbsorb}", labelStyle);
        StatRow("피해흡수 3", () => player.AddFlatDamageAbsorb(3), () => player.AddFlatDamageAbsorb(-3));

        GUILayout.Space(6f);
        GUILayout.Label($"받는피해 감소 {player.IncomingDamageReductionBonusPercent:0.#}%", labelStyle);
        StatRow("피해감소 5%p", () => player.AddIncomingDamageReductionPercent(5f), () => player.AddIncomingDamageReductionPercent(-5f));

        GUILayout.Space(6f);
        GUILayout.Label($"스태미나 소모 감소 {player.StaminaCostReductionBonusPercent:0.#}%", labelStyle);
        StatRow("소모감소 10%p", () => player.AddStaminaCostReductionPercent(10f), () => player.AddStaminaCostReductionPercent(-10f));

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void StatRow(string label, System.Action onPlus, System.Action onMinus)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, labelStyle, GUILayout.Width(190f));
        if (GUILayout.Button("-", buttonStyle, GUILayout.Width(46f))) onMinus();
        if (GUILayout.Button("+", buttonStyle, GUILayout.Width(46f))) onPlus();
        GUILayout.EndHorizontal();
    }

    // ───────── 몬스터 소환 패널 ─────────

    void DrawMonsterPanel(float x, float y)
    {
        GUILayout.BeginArea(new Rect(x, y, MonsterPanelW, 520f), panelStyle);
        GUILayout.Space(6f);
        GUILayout.Label("몬스터 소환 (F6로 닫기)", titleStyle);

        if (SpawnButton("스켈레톤")) Spawn(CampaignSpawnTemplates.Skeleton);
        if (SpawnButton("정예 스켈레톤")) Spawn(CampaignSpawnTemplates.EliteSkeleton);
        if (SpawnButton("고블린")) Spawn(CampaignSpawnTemplates.Goblin);
        if (SpawnButton("정예 고블린")) Spawn(CampaignSpawnTemplates.EliteGoblin);
        if (SpawnButton("크림슨 고블린")) Spawn(CampaignSpawnTemplates.CrimsonGoblin);
        if (SpawnButton("날개눈")) Spawn(CampaignSpawnTemplates.FlyingEye);
        if (SpawnButton("정예 날개눈")) Spawn(CampaignSpawnTemplates.EliteFlyingEye);

        GUILayout.Space(8f);
        if (SpawnButton("보스 (데스 브링어)")) SpawnBoss();
        if (SpawnButton("스켈레톤 보스 (분노·소환)")) SpawnEnragedSkeletonBoss();

        GUILayout.Space(10f);
        if (GUILayout.Button("필드 몬스터 전부 제거", buttonStyle))
            ClearFieldMonsters();

        GUILayout.EndArea();
    }

    bool SpawnButton(string label) => GUILayout.Button(label, buttonStyle);

    void Spawn(GameObject template)
    {
        if (template == null)
        {
            Debug.LogWarning("[SkillTestDebugTools] 템플릿을 찾을 수 없습니다.");
            return;
        }

        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        float dir = (player != null && player.GetComponent<SpriteRenderer>() is SpriteRenderer sr && sr.flipX) ? -1f : 1f;
        Vector3 spawnPos = basePos + new Vector3(dir * 2.5f, 0f, 0f);

        GameObject spawned = Instantiate(template, spawnPos, Quaternion.identity);
        spawned.SetActive(true);

        // MonsterSpawner.SpawnMonster와 동일한 안전 리셋 — 템플릿이 비활성/정지 상태여도 정상 개체로 시작.
        if (spawned.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        if (spawned.TryGetComponent<Rigidbody2D>(out var rb) && rb.bodyType != RigidbodyType2D.Dynamic) rb.bodyType = RigidbodyType2D.Dynamic;
        if (spawned.TryGetComponent<Animator>(out var anim)) anim.enabled = true;
    }

    void SpawnBoss()
    {
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        float groundY = MonsterSpawner.ResolvePlayfieldGroundY(basePos.y);
        GameObject template = BringerOfDeathBossFactory.CreateTemplate(new Vector3(basePos.x + 40f, 36f, 0f), 1f);
        if (template == null)
        {
            Debug.LogWarning("[SkillTestDebugTools] 보스 템플릿 생성 실패.");
            return;
        }

        Vector3 spawnPos = new Vector3(basePos.x + 4f, groundY, 0f);
        GameObject instance = Instantiate(template, spawnPos, Quaternion.identity);
        instance.SetActive(true);
        MonsterSpawner.AlignBossFeetToGround(instance, groundY);
    }

    /// <summary>스테이지 1 전용 보스(분노 페이즈·잡몹 소환)를 씬의 단일 "Boss" 오브젝트에서 직접 활성화.
    /// 실제 게임에서는 StageManager.ActivateSceneBoss()가 캠페인 인덱스로 판단하지만, 스킬 테스트
    /// 샌드박스는 그 인덱스를 설정하지 않아(항상 0) 거기선 분노 보스로 못 갔음 — 이 버튼은 그 판단을
    /// 건너뛰고 바로 분노 컴포넌트를 켠다.</summary>
    void SpawnEnragedSkeletonBoss()
    {
        EnragedSkeletonBossAI enragedAi = null;
        foreach (EnragedSkeletonBossAI candidate in Resources.FindObjectsOfTypeAll<EnragedSkeletonBossAI>())
        {
            if (candidate != null && candidate.gameObject.scene.IsValid())
            {
                enragedAi = candidate;
                break;
            }
        }

        if (enragedAi == null)
        {
            Debug.LogWarning("[SkillTestDebugTools] 씬에서 EnragedSkeletonBossAI를 찾을 수 없습니다.");
            return;
        }

        GameObject bossGo = enragedAi.gameObject;
        BossAI baseAi = bossGo.GetComponent<BossAI>();

        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        float groundY = MonsterSpawner.ResolvePlayfieldGroundY(basePos.y);
        bossGo.transform.position = new Vector3(basePos.x + 4f, groundY, 0f);

        bossGo.SetActive(true);
        if (baseAi != null) baseAi.enabled = false;
        enragedAi.enabled = true;
        MonsterSpawner.AlignBossFeetToGround(bossGo, groundY);
    }

    void ClearFieldMonsters()
    {
        const float TemplateMinY = 18f; // 오프스크린 템플릿은 건드리지 않음(StageManager와 동일 기준).

        DestroyAllOnField(FindObjectsByType<EnemyAI>());
        DestroyAllOnField(FindObjectsByType<EnemyDashAI>());
        DestroyAllOnField(FindObjectsByType<EnemyRangedAI>());
        DestroyAllOnField(FindObjectsByType<EnemyFlyingEyeAI>());
        DestroyAllOnField(FindObjectsByType<BringerOfDeathBossAI>());

        // 씬 단일 보스(Boss 오브젝트)는 Destroy 대신 비활성화만 — 다음에 또 소환해야 하므로 보존.
        foreach (BossAI b in FindObjectsByType<BossAI>())
            if (b != null) b.gameObject.SetActive(false);

        void DestroyAllOnField<T>(T[] items) where T : Component
        {
            foreach (T item in items)
            {
                if (item == null) continue;
                if (item.transform.position.y >= TemplateMinY) continue;
                Destroy(item.gameObject);
            }
        }
    }
}
