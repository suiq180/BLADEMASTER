using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 스킬 테스트(SkillTestEntry) 샌드박스 전용 디버그 도구. F5=스탯 조절, F6=몬스터 소환, F7=스킬 등급·레벨.
/// 실제 게임 플레이(SkillTestSession.FreezeWaveProgression == false)에서는 절대 생성되지 않음.
/// </summary>
public class SkillTestDebugTools : MonoBehaviour
{
    const float StatPanelW = 360f;
    const float MonsterPanelW = 320f;
    const float SkillPanelW = 470f;
    static readonly SkillTier[] TierOrder = { SkillTier.Common, SkillTier.Rare, SkillTier.Epic, SkillTier.Legendary };
    static readonly SkillTier[] LegendaryOnly = { SkillTier.Legendary };

    [Tooltip("2026-10-07: 4K 등 고해상도에서 OnGUI가 너무 작게 보인다는 피드백 — PlayerStatsOverlay와 동일한 GUI.matrix 확대 적용.")]
    [Range(1f, 4f)] public float uiScale = 2.4f;

    PlayerController player;
    bool showStatPanel;
    bool showMonsterPanel;
    bool showSkillPanel;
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
        if (Input.GetKeyDown(KeyCode.F7)) showSkillPanel = !showSkillPanel;

        PinDummy();
    }

    void OnEnable() => EnemyDamageBridge.EnemyDamaged += OnEnemyDamaged;

    void OnDisable()
    {
        EnemyDamageBridge.EnemyDamaged -= OnEnemyDamaged;
        DamageCalc.ForceNoVariance = false;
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
        if (!showStatPanel && !showMonsterPanel && !showSkillPanel) return;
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
        {
            DrawMonsterPanel(x, 16f);
            x += MonsterPanelW + 12f;
        }
        if (showSkillPanel)
            DrawSkillPanel(x, 16f);
    }

    // ───────── 스킬 등급·레벨 패널 ─────────

    /// <summary>등급을 바꾸면 다음 시전부터 바로 반영. 슬래시 대시는 등급으로 정해지는 수치를 캐시하므로 재계산 호출.</summary>
    void DrawSkillPanel(float x, float y)
    {
        GUILayout.BeginArea(new Rect(x, y, SkillPanelW, 440f), panelStyle);
        GUILayout.Space(6f);
        GUILayout.Label("스킬 등급 (F7로 닫기)", titleStyle);

        PlayerSkillUnlocks g = player != null ? player.GetComponent<PlayerSkillUnlocks>() : null;
        if (g == null)
        {
            GUILayout.Label("플레이어 연결 중…", labelStyle);
            GUILayout.EndArea();
            return;
        }

        SkillTierRow("Q 교차 베기", g.crossSlashTier, t => g.crossSlashTier = t,
            g.crossSlashSkillLevel, d => g.crossSlashSkillLevel = Mathf.Max(1, g.crossSlashSkillLevel + d));
        SkillTierRow("W 검기", g.bladeBoltTier, t => g.bladeBoltTier = t,
            g.bladeBoltSkillLevel, d => g.bladeBoltSkillLevel = Mathf.Max(1, g.bladeBoltSkillLevel + d));
        SkillTierRow("E 슬래시 대시", g.slashDashTier, t => { g.slashDashTier = t; RefreshSlashDash(); },
            g.slashDashSkillLevel, d => { g.slashDashSkillLevel = Mathf.Max(1, g.slashDashSkillLevel + d); RefreshSlashDash(); });
        // R은 전설 등급만 존재 → 등급 버튼은 전설 하나만
        SkillTierRow("R 검기난무", g.bladeStormTier, t => g.bladeStormTier = t,
            g.bladeStormSkillLevel, d => g.bladeStormSkillLevel = Mathf.Max(1, g.bladeStormSkillLevel + d),
            LegendaryOnly);

        GUILayout.Space(10f);
        GUILayout.Label("Q·W·E 등급 한 번에", labelStyle);
        GUILayout.BeginHorizontal();
        foreach (SkillTier t in TierOrder)
        {
            if (TierButton(t, false))
            {
                g.crossSlashTier = g.bladeBoltTier = g.slashDashTier = t;
                RefreshSlashDash();
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }

    void SkillTierRow(string name, SkillTier current, System.Action<SkillTier> setTier, int level, System.Action<int> addLevel,
        SkillTier[] tiers = null)
    {
        tiers ??= TierOrder;
        GUILayout.Space(8f);
        GUILayout.BeginHorizontal();
        Color old = GUI.contentColor;
        GUILayout.Label(name, labelStyle, GUILayout.Width(170f));
        GUI.contentColor = SkillTierUtil.GetColor(current);
        GUILayout.Label($"{SkillTierUtil.ShortKo(current)} · Lv{level}", labelStyle, GUILayout.Width(130f));
        GUI.contentColor = old;
        if (GUILayout.Button("-", buttonStyle, GUILayout.Width(46f))) addLevel(-1);
        if (GUILayout.Button("+", buttonStyle, GUILayout.Width(46f))) addLevel(1);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        foreach (SkillTier t in tiers)
            if (TierButton(t, t == current)) setTier(t);
        GUILayout.EndHorizontal();
    }

    readonly System.Collections.Generic.Dictionary<(SkillTier, bool), GUIStyle> tierButtonStyles = new();

    /// <summary>등급 색 단색 버튼. 선택된 등급은 밝은 등급색 + 검은 글씨, 나머지는 어둡게.
    /// (기본 버튼 스킨에 backgroundColor를 곱하면 너무 어두워져 글씨가 안 보였음)</summary>
    bool TierButton(SkillTier t, bool selected)
    {
        if (!tierButtonStyles.TryGetValue((t, selected), out GUIStyle style))
        {
            Color c = SkillTierUtil.GetColor(t);
            Color normal = selected ? c : Color.Lerp(c, Color.black, 0.62f);
            Color hover = selected ? Color.Lerp(c, Color.white, 0.25f) : Color.Lerp(c, Color.black, 0.4f);
            Color text = selected ? new Color(0.05f, 0.05f, 0.07f) : Color.Lerp(c, Color.white, 0.55f);
            style = new GUIStyle(buttonStyle)
            {
                fontStyle = selected ? FontStyle.Bold : FontStyle.Normal,
                normal = { background = SolidTex(normal), textColor = text },
                hover = { background = SolidTex(hover), textColor = text },
                active = { background = SolidTex(c), textColor = new Color(0.05f, 0.05f, 0.07f) },
            };
            tierButtonStyles[(t, selected)] = style;
        }
        return GUILayout.Button(SkillTierUtil.ShortKo(t), style, GUILayout.Width(108f), GUILayout.Height(34f));
    }

    static Texture2D SolidTex(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }

    void RefreshSlashDash()
    {
        PlayerSlashDashSkill slash = player != null ? player.GetComponent<PlayerSlashDashSkill>() : null;
        if (slash != null) slash.ApplyProgressionFromUnlocks();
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
        GUILayout.Label($"이동속도 {player.moveSpeed:0.00} (+{player.MoveSpeedBonusPercent:0}%)", labelStyle);
        StatRow("이동속도 5%p", () => player.AddMoveSpeedBonusPercent(5f), () => player.AddMoveSpeedBonusPercent(-5f));

        var stats = CombatBalanceConfig.Active.stats;
        GUILayout.Space(6f);
        GUILayout.Label($"공격력 {player.AttackPower} (스탯 +{player.BonusAttack})", labelStyle);
        StatRow($"공격력 {stats.attackPerStack}", () => player.AddAttack(stats.attackPerStack), () => player.AddAttack(-stats.attackPerStack));

        GUILayout.Space(6f);
        GUILayout.Label($"치명 확률 {player.CritChance * 100f:0.#}%", labelStyle);
        StatRow($"치명확률 {stats.critChancePerStack * 100f:0}%p", () => player.AddCritChance(stats.critChancePerStack), () => player.AddCritChance(-stats.critChancePerStack));

        GUILayout.Space(6f);
        GUILayout.Label($"치명 피해 {player.CritDamage * 100f:0}%", labelStyle);
        StatRow($"치명피해 {stats.critDamagePerStack * 100f:0}%p", () => player.AddCritDamage(stats.critDamagePerStack), () => player.AddCritDamage(-stats.critDamagePerStack));

        GUILayout.Space(6f);
        GUILayout.Label($"방어 관통 {player.DefensePenetration * 100f:0}%", labelStyle);
        StatRow($"관통 {stats.penetrationPerStack * 100f:0}%p", () => player.AddDefensePenetration(stats.penetrationPerStack), () => player.AddDefensePenetration(-stats.penetrationPerStack));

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
        StatRow("피해감소 1스택", () => player.AddIncomingDamageReductionPercent(5f), () => player.AddIncomingDamageReductionPercent(-5f));

        GUILayout.Space(6f);
        GUILayout.Label($"스태미나 소모 감소 {player.StaminaCostReductionBonusPercent:0.#}%", labelStyle);
        StatRow("소모감소 1스택", () => player.AddStaminaCostReductionPercent(10f), () => player.AddStaminaCostReductionPercent(-10f));

        // 2026-11-23 인벤토리 칸 +1. 샌드박스는 인벤 바를 숨기므로 숫자만 확인용(실제 칸 UI는 일반 게임에서 보임).
        GUILayout.Space(6f);
        GUILayout.Label($"인벤토리 칸 {RunInventoryState.SlotCount} / 최대 {RunInventoryState.SlotCap}", labelStyle);
        StatRow("인벤 칸 1", () => RunInventoryState.TryAddBonusSlot(), () => RunInventoryState.TryRemoveBonusSlot());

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
        GUILayout.BeginArea(new Rect(x, y, MonsterPanelW, 840f), panelStyle);
        GUILayout.Space(6f);
        GUILayout.Label("몬스터 소환 (F6로 닫기)", titleStyle);

        if (SpawnButton("스켈레톤")) Spawn(CampaignSpawnTemplates.Skeleton);
        if (SpawnButton("정예 스켈레톤")) Spawn(CampaignSpawnTemplates.EliteSkeleton);
        if (SpawnButton("고블린")) Spawn(CampaignSpawnTemplates.Goblin);
        if (SpawnButton("정예 고블린")) Spawn(CampaignSpawnTemplates.EliteGoblin);
        if (SpawnButton("크림슨 고블린")) Spawn(CampaignSpawnTemplates.CrimsonGoblin);
        if (SpawnButton("날개눈")) Spawn(CampaignSpawnTemplates.FlyingEye);
        if (SpawnButton("정예 날개눈")) Spawn(CampaignSpawnTemplates.EliteFlyingEye);
        if (SpawnButton("버섯 괴물")) Spawn(CampaignSpawnTemplates.Mushroom);
        if (SpawnButton("독버섯 (정예)")) Spawn(CampaignSpawnTemplates.PoisonMushroom);
        // 패널 높이를 늘리지 않게 개구리 3종은 한 줄로
        GUILayout.BeginHorizontal();
        if (SpawnButton("개구리 방패")) Spawn(CampaignSpawnTemplates.FrogGrunt);
        if (SpawnButton("창병")) Spawn(CampaignSpawnTemplates.FrogGuardian);
        if (SpawnButton("투척병")) Spawn(CampaignSpawnTemplates.FrogPotion);
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        if (SpawnButton("보스 (데스 브링어)")) SpawnBoss();
        if (SpawnButton("스켈레톤 보스 (분노·소환)")) SpawnEnragedSkeletonBoss();
        // 맵 보스(맵별 몬스터·보스 기획서 §7) — 수치는 해당 맵 스테이지 값
        GUILayout.BeginHorizontal();
        if (SpawnButton("강령술사")) SpawnMapBoss("Bosses/Boss_Necromancer", 1);
        if (SpawnButton("그림자")) SpawnMapBoss("Bosses/Boss_ShadowWizard", 2);
        if (SpawnButton("대악마")) SpawnMapBoss("Bosses/Boss_Demon", 3);
        GUILayout.EndHorizontal();

        GUILayout.Space(10f);
        if (GUILayout.Button("필드 몬스터 전부 제거", buttonStyle))
            ClearFieldMonsters();

        DrawDpsMeter();

        GUILayout.EndArea();
    }

    // ───────── DPS 측정기 (전투밸런스 기획서 §9) ─────────

    const float DpsWindow = 10f;
    static readonly int[] DummyDefenses = { 0, 10, 50, 80 };
    GameObject dpsDummy;
    Vector3 dpsDummyPos;
    int dpsDummyDefense;
    readonly System.Collections.Generic.List<(float t, int dmg)> dpsHits = new System.Collections.Generic.List<(float, int)>();
    long dpsTotal;
    int dpsHitCount, dpsCritCount;
    float dpsFirstHit = -1f;

    void DrawDpsMeter()
    {
        GUILayout.Space(12f);
        GUILayout.Label("DPS 측정기 (허수아비)", titleStyle);

        GUILayout.BeginHorizontal();
        GUILayout.Label("DEF", labelStyle, GUILayout.Width(40f));
        foreach (int def in DummyDefenses)
            if (GUILayout.Button(dpsDummy != null && dpsDummyDefense == def ? $"[{def}]" : def.ToString(), buttonStyle))
                SpawnDpsDummy(def);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("기록 초기화", buttonStyle)) ResetDps();
        if (GUILayout.Button("허수아비 제거", buttonStyle)) { if (dpsDummy != null) Destroy(dpsDummy); ResetDps(); }
        GUILayout.EndHorizontal();

        if (GUILayout.Button(DamageCalc.ForceNoVariance ? "피해 편차: 끔(측정용)" : "피해 편차: 설정대로", buttonStyle))
            DamageCalc.ForceNoVariance = !DamageCalc.ForceNoVariance;

        if (dpsDummy == null)
        {
            GUILayout.Label("허수아비 없음 — DEF를 골라 세우세요", labelStyle);
            return;
        }

        float now = Time.time;
        dpsHits.RemoveAll(h => now - h.t > DpsWindow);
        int recent = 0;
        foreach (var h in dpsHits) recent += h.dmg;
        // 첫 타격 직후 0초로 나누지 않게 최소 1초로 잼
        float span = dpsFirstHit < 0f ? 0f : Mathf.Clamp(now - dpsFirstHit, 1f, DpsWindow);
        float dps = span > 0f ? recent / span : 0f;

        GUILayout.Label($"최근 10초 DPS  {dps:0.0}", labelStyle);
        GUILayout.Label($"총 피해  {dpsTotal}  ·  타격 {dpsHitCount}회", labelStyle);
        GUILayout.Label($"치명률  {(dpsHitCount > 0 ? 100f * dpsCritCount / dpsHitCount : 0f):0.0}%", labelStyle);
        GUILayout.Label($"측정 시간  {(dpsFirstHit < 0f ? 0f : now - dpsFirstHit):0.0}초", labelStyle);
    }

    void SpawnDpsDummy(int defense)
    {
        if (dpsDummy != null) Destroy(dpsDummy);
        ResetDps();
        GameObject template = CampaignSpawnTemplates.Skeleton;
        if (template == null || player == null) return;

        float dir = player.GetComponent<SpriteRenderer>() is SpriteRenderer sr && sr.flipX ? -1f : 1f;
        dpsDummyPos = player.transform.position + new Vector3(dir * 2.2f, 0.2f, 0f);
        // 꺼진 부모 아래에서 만들어 Awake(체력 초기화) 전에 값을 바꾼 뒤 꺼냄
        var holder = new GameObject("DummyHolder");
        holder.SetActive(false);
        dpsDummy = Instantiate(template, dpsDummyPos, Quaternion.identity, holder.transform);
        dpsDummy.name = "[DPS 허수아비]";
        var enemy = dpsDummy.GetComponent<EnemyAI>();
        enemy.maxHealth = 10000000;
        enemy.attackDamage = 0;
        enemy.moveSpeed = 0f;
        enemy.defense = defense;
        dpsDummyDefense = defense;
        dpsDummy.SetActive(true);
        dpsDummy.transform.SetParent(null, true);
        Destroy(holder);
        if (dpsDummy.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        if (dpsDummy.TryGetComponent<Rigidbody2D>(out var rb)) rb.bodyType = RigidbodyType2D.Dynamic;
        if (dpsDummy.TryGetComponent<Animator>(out var anim)) anim.enabled = true;
    }

    /// 넉백·스턴으로 밀리지 않게 매 프레임 제자리.
    void PinDummy()
    {
        if (dpsDummy == null) return;
        dpsDummy.transform.position = dpsDummyPos;
        if (dpsDummy.TryGetComponent<Rigidbody2D>(out var rb)) rb.linearVelocity = Vector2.zero;
    }

    void ResetDps()
    {
        dpsHits.Clear();
        dpsTotal = 0;
        dpsHitCount = dpsCritCount = 0;
        dpsFirstHit = -1f;
    }

    void OnEnemyDamaged(IEnemyHealth target, GameObject go, DamageInfo info, DamageResult result)
    {
        if (dpsDummy == null || go != dpsDummy) return;
        if (dpsFirstHit < 0f) dpsFirstHit = Time.time;
        dpsHits.Add((Time.time, result.final));
        dpsTotal += result.final;
        dpsHitCount++;
        if (result.isCrit) dpsCritCount++;
    }

    bool SpawnButton(string label) => GUILayout.Button(label, buttonStyle);

    void SpawnMapBoss(string resourcePath, int stage)
    {
        var prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null) { Debug.LogWarning("[SkillTest] 맵 보스 프리팹 없음: " + resourcePath); return; }
        Transform p = GameRefs.GetPlayerTransform();
        float groundY = MonsterSpawner.ResolvePlayfieldGroundY(p != null ? p.position.y : -2.92f);
        var go = Instantiate(prefab, new Vector3((p != null ? p.position.x : 0f) + 6f, groundY, 0f), Quaternion.identity);
        CombatBalance.ApplyToBoss(go.GetComponent<MapBossBase>(), stage);
    }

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

        // 실전과 같은 수치로 확인하도록 스테이지 1·웨이브 1 기준 밸런스 적용(정예는 EliteMarker로 한 번만)
        CombatBalance.ApplyToSpawnedEnemy(spawned, 1, 1, 1f, 1f, false);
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
        DestroyAllOnField(FindObjectsByType<MapBossBase>());   // 맵 보스(강령술사·그림자·대악마) — 프리팹에서 소환한 복제본이라 Destroy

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
