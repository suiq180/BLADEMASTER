using UnityEngine;

public class PlayerStatsOverlay : MonoBehaviour
{
    public static PlayerStatsOverlay Instance { get; private set; }

    PlayerController player;
    PlayerCrossSlashSkill skillCrossSlash;
    PlayerBladeBoltSkill skillBladeBolt;
    PlayerSlashDashSkill skillSlashDash;
    PlayerDualSkillsGH skillBladeStorm;

    GUIStyle panelStyle;
    GUIStyle titleStyle;
    GUIStyle valueStyle;
    Texture2D barWhiteTex;

    [Range(1f, 4f)] public float uiScale = 2.8f;
    public bool visibleByDefault = false;
    bool isVisible;

    public static PlayerStatsOverlay Ensure(PlayerController pc)
    {
        if (Instance != null)
        {
            Instance.Bind(pc);
            return Instance;
        }

        GameObject go = new GameObject("[PlayerStatsOverlay]");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<PlayerStatsOverlay>();
        Instance.Bind(pc);
        return Instance;
    }

    public void Bind(PlayerController pc)
    {
        player = pc;
        if (pc == null) return;
        skillCrossSlash ??= pc.GetComponent<PlayerCrossSlashSkill>();
        skillBladeBolt ??= pc.GetComponent<PlayerBladeBoltSkill>();
        skillSlashDash ??= pc.GetComponent<PlayerSlashDashSkill>();
        skillBladeStorm ??= pc.GetComponent<PlayerDualSkillsGH>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        isVisible = visibleByDefault;
    }

    void Update()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            skillCrossSlash ??= player.GetComponent<PlayerCrossSlashSkill>();
            skillBladeBolt ??= player.GetComponent<PlayerBladeBoltSkill>();
            skillSlashDash ??= player.GetComponent<PlayerSlashDashSkill>();
            skillBladeStorm ??= player.GetComponent<PlayerDualSkillsGH>();
        }

        if (Input.GetKeyDown(KeyCode.F2))
            isVisible = !isVisible;
    }

    void OnGUI()
    {
        if (!isVisible || player == null) return;

        EnsureStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        float s = Mathf.Max(1f, uiScale);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        float x = 16f;
        float y = 16f;
        float w = 380f;
        float h = 380f;
        GUI.Box(new Rect(x, y, w, h), GUIContent.none, panelStyle);

        GUILayout.BeginArea(new Rect(x + 14f, y + 10f, w - 28f, h - 20f));
        GUILayout.Label("PLAYER STATS", titleStyle);
        GUILayout.Space(6f);
        GUILayout.Label($"HP: {player.CurrentHealth} / {player.maxHealth}", valueStyle);
        GUILayout.Label($"ATK: {player.AttackPower}  치명 {player.CritChance * 100f:0.#}%", valueStyle);
        GUILayout.Label($"STA: {Mathf.RoundToInt(player.CurrentStamina)} / {Mathf.RoundToInt(player.MaxStamina)}", valueStyle);

        if (player.HpRegenPerSecond > 0.05f || player.FlatDamageAbsorb > 0 ||
            player.IncomingDamageReductionBonusPercent > 0.05f)
        {
            GUILayout.Space(4f);
            if (player.HpRegenPerSecond > 0.05f)
                GUILayout.Label($"HP Regen: +{player.HpRegenPerSecond:0.#}/s", valueStyle);
            if (player.FlatDamageAbsorb > 0)
                GUILayout.Label($"Absorb: -{player.FlatDamageAbsorb} flat", valueStyle);
            if (player.IncomingDamageReductionBonusPercent > 0.05f)
                GUILayout.Label($"Mitigation: −{player.IncomingDamageReductionBonusPercent:0.#}% incoming", valueStyle);
        }

        GUILayout.Space(8f);

        PlayerSkillUnlocks gates = player.GetComponent<PlayerSkillUnlocks>();

        bool showCross = skillCrossSlash != null && gates != null && gates.crossSlashUnlocked;
        bool showBolt = skillBladeBolt != null && gates != null && gates.bladeBoltUnlocked;
        bool showSlashE = skillSlashDash != null && gates != null && gates.slashDashUnlocked;
        bool showStorm = skillBladeStorm != null && gates != null && gates.bladeStormUnlocked;

        if (showCross || showBolt || showSlashE || showStorm)
        {
            GUILayout.Label("SKILLS (남은 / 최대 초)", titleStyle);

            if (showCross)
            {
                string t = $"{SkillTierUtil.ShortKo(gates.crossSlashTier)}·Lv.{gates.crossSlashSkillLevel}";
                DrawSkillCooldownRow($"Q 교차 베기 ({t})", skillCrossSlash.CooldownRemaining,
                    skillCrossSlash.cooldown, skillCrossSlash.staminaCost, player.CurrentStamina);
                DrawCooldownBar(skillCrossSlash.CooldownRemaining, skillCrossSlash.cooldown);
            }

            if (showBolt)
            {
                DrawSkillCooldownRow($"W 검기 원거리 ({SkillTierUtil.ShortKo(gates.bladeBoltTier)}) · Lv.{gates.bladeBoltSkillLevel}",
                    skillBladeBolt.CooldownRemaining, skillBladeBolt.cooldown, skillBladeBolt.staminaCost, player.CurrentStamina);
                DrawCooldownBar(skillBladeBolt.CooldownRemaining, skillBladeBolt.cooldown);
            }

            if (showSlashE)
            {
                string qTier = $"{SkillTierUtil.ShortKo(gates.slashDashTier)}·Lv.{gates.slashDashSkillLevel}";
                if (gates.slashDashSkillLevel >= 5) qTier += "·진화";
                DrawSkillCooldownRow($"E 슬래시 대시 ({qTier})", skillSlashDash.CooldownRemaining, skillSlashDash.cooldown,
                    skillSlashDash.staminaCost, player.CurrentStamina);
                DrawCooldownBar(skillSlashDash.CooldownRemaining, skillSlashDash.cooldown);
            }

            if (showStorm)
            {
                string t = $"{SkillTierUtil.ShortKo(gates.bladeStormTier)}·Lv.{gates.bladeStormSkillLevel}";
                DrawSkillCooldownRow($"R 검기난무 ({t})", skillBladeStorm.StormCooldownRemaining,
                    skillBladeStorm.stormCooldown, 0f, player.CurrentStamina);
                DrawCooldownBar(skillBladeStorm.StormCooldownRemaining, skillBladeStorm.stormCooldown);
            }
        }

        GUILayout.EndArea();
        GUI.matrix = oldMatrix;
    }

    void EnsureStyles()
    {
        if (panelStyle == null)
        {
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = MakeTex(new Color(0.05f, 0.07f, 0.11f, 0.78f));
            panelStyle.border = new RectOffset(2, 2, 2, 2);
        }

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.fontSize = 20;
            titleStyle.normal.textColor = new Color(0.35f, 0.95f, 1f, 1f);
        }

        if (valueStyle == null)
        {
            valueStyle = new GUIStyle(GUI.skin.label);
            valueStyle.fontSize = 18;
            valueStyle.normal.textColor = Color.white;
        }
    }

    Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    void DrawSkillCooldownRow(string key, float remaining, float maxCd, float staminaCost, float currentStamina)
    {
        bool cdDone = remaining <= 0.02f;
        bool stamOk = staminaCost <= 0.01f || currentStamina >= staminaCost;
        if (!cdDone)
            GUILayout.Label($"{key}: {remaining:0.00}s / {maxCd:0.0}s", valueStyle);
        else if (!stamOk)
            GUILayout.Label($"{key}: READY (스태미나 {currentStamina:0}/{staminaCost:0})", valueStyle);
        else
            GUILayout.Label($"{key}: READY", valueStyle);
    }

    void DrawCooldownBar(float remaining, float maxCd)
    {
        const float barW = 260f;
        const float barH = 7f;
        if (barWhiteTex == null)
            barWhiteTex = MakeTex(Color.white);

        float t = maxCd > 0.01f ? Mathf.Clamp01(remaining / maxCd) : 0f;
        Rect r = GUILayoutUtility.GetRect(barW, barH);

        GUI.color = new Color(0.1f, 0.11f, 0.14f, 0.92f);
        GUI.DrawTexture(r, barWhiteTex);
        GUI.color = new Color(0.22f, 0.88f, 0.98f, 0.95f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * t, r.height), barWhiteTex);
        GUI.color = Color.white;
    }
}
