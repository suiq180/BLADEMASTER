using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum StatOfferKind
{
    MaxHealthPlus20,
    MaxStaminaPlus15,
    MoveSpeedPlus5Pct,
    AttackSpeedPlus5Pct
}

public enum SkillOfferKind
{
    SlashDash,
    SkillX,
    DualGH
}

[Serializable]
public struct WaveBonusOffer
{
    public bool isSkill;
    public StatOfferKind stat;
    public SkillOfferKind skill;
    public SkillTier slashTier;

    public static WaveBonusOffer Stat(StatOfferKind k) =>
        new WaveBonusOffer { isSkill = false, stat = k };

    public static WaveBonusOffer Skill(SkillOfferKind k, SkillTier tier) =>
        new WaveBonusOffer { isSkill = true, skill = k, slashTier = k == SkillOfferKind.SlashDash ? tier : SkillTier.Common };
}

public class WaveBonusManager : MonoBehaviour
{
    public static WaveBonusManager Instance { get; private set; }

    [Header("Wave 3+ skill slot")]
    [Tooltip("3칸 중 하나가 스킬(또는 강화) 후보가 될 확률. 웨이브 1은 스킬 없음, 웨이브 2는 100% 강제.")]
    [Range(0f, 1f)] public float skillSlotChanceWave3Plus = 0.2f;

    [Header("Optional UI")]
    public GameObject panelRoot;
    public TMP_Text titleText;
    public TMP_Text option1Text;
    public TMP_Text option2Text;
    public TMP_Text option3Text;
    public TMP_Text helpText;

    [Header("Selection")]
    public bool pauseDuringSelection = true;
    public float autoPickSeconds = 10f;

    bool selecting;
    float selectionStartedAt;
    WaveBonusOffer[] currentOffers;
    Action onPicked;
    int clearedWaveContext;

    PlayerController cachedPlayer;
    PlayerSkillX cachedSkillX;
    PlayerDualSkillsGH cachedSkillGH;
    PlayerSlashDashSkill cachedSlashDash;

    GUIStyle panelStyle;
    GUIStyle headerStyle;
    GUIStyle subStyle;
    GUIStyle optionStyle;
    [Range(1f, 4f)] public float uiScale = 1.8f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetPanel(false);
    }

    void Update()
    {
        if (!selecting) return;

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            Pick(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            Pick(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            Pick(2);

        if (selecting && Time.unscaledTime - selectionStartedAt >= Mathf.Max(1f, autoPickSeconds))
            Pick(UnityEngine.Random.Range(0, 3));
    }

    void OnGUI()
    {
        if (!selecting) return;
        if (panelRoot != null && panelRoot.activeInHierarchy) return;

        EnsureGuiStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        float s = Mathf.Max(1f, uiScale);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        float w = 720f;
        float contentTop = 100f;
        float optionHeight = 78f;
        float optionGap = 10f;
        float bottomPadding = 18f;
        float h = contentTop + (optionHeight * 3f) + (optionGap * 2f) + bottomPadding;
        float x = ((Screen.width / s) - w) * 0.5f;
        float y = ((Screen.height / s) - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), GUIContent.none, panelStyle);
        GUI.Label(new Rect(x + 18f, y + 14f, w - 36f, 44f),
            $"Wave {clearedWaveContext} Clear — Pick 1", headerStyle);
        float left = Mathf.Max(0f, autoPickSeconds - (Time.unscaledTime - selectionStartedAt));
        GUI.Label(new Rect(x + 18f, y + 58f, w - 36f, 30f), $"Press 1/2/3  (auto {Mathf.CeilToInt(left)}s)", subStyle);

        float buttonWidth = w - 40f;
        float buttonX = x + 20f;
        float firstButtonY = y + contentTop;
        DrawOptionButton(0, new Rect(buttonX, firstButtonY, buttonWidth, optionHeight));
        DrawOptionButton(1, new Rect(buttonX, firstButtonY + optionHeight + optionGap, buttonWidth, optionHeight));
        DrawOptionButton(2, new Rect(buttonX, firstButtonY + (optionHeight + optionGap) * 2f, buttonWidth, optionHeight));

        GUI.matrix = oldMatrix;
    }

    void DrawOptionButton(int index, Rect rect)
    {
        if (currentOffers == null || index < 0 || index >= currentOffers.Length) return;
        string label = $"[{index + 1}] {GetOptionLabel(currentOffers[index])}";

        Color old = GUI.contentColor;
        if (currentOffers[index].isSkill)
            GUI.contentColor = GetOfferAccent(currentOffers[index]);

        if (GUI.Button(rect, label, optionStyle))
            Pick(index);

        GUI.contentColor = old;
    }

    static Color GetOfferAccent(WaveBonusOffer o)
    {
        if (!o.isSkill) return Color.white;
        if (o.skill == SkillOfferKind.SlashDash)
            return SkillTierUtil.GetColor(o.slashTier);
        return new Color(0.5f, 0.82f, 1f, 1f);
    }

    void EnsureGuiStyles()
    {
        if (panelStyle == null)
        {
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = MakeTex(new Color(0.04f, 0.06f, 0.1f, 0.95f));
        }

        if (headerStyle == null)
        {
            headerStyle = new GUIStyle(GUI.skin.label);
            headerStyle.fontSize = 32;
            headerStyle.fontStyle = FontStyle.Bold;
            headerStyle.normal.textColor = new Color(0.35f, 1f, 1f, 1f);
        }

        if (subStyle == null)
        {
            subStyle = new GUIStyle(GUI.skin.label);
            subStyle.fontSize = 20;
            subStyle.normal.textColor = new Color(0.85f, 0.92f, 1f, 1f);
        }

        if (optionStyle == null)
        {
            optionStyle = new GUIStyle(GUI.skin.button);
            optionStyle.fontSize = 20;
            optionStyle.fontStyle = FontStyle.Bold;
            optionStyle.alignment = TextAnchor.MiddleLeft;
            optionStyle.padding = new RectOffset(20, 10, 12, 10);
            optionStyle.wordWrap = true;
        }
    }

    Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    public static WaveBonusManager Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("[WaveBonusManager]");
        return go.AddComponent<WaveBonusManager>();
    }

    /// <param name="clearedWaveNumber">방금 클리어한 웨이브 번호 (1부터).</param>
    public void BeginSelection(PlayerController player, PlayerSkillX skillX, PlayerDualSkillsGH skillGH, int clearedWaveNumber, Action onCompleted)
    {
        if (selecting) return;

        cachedPlayer = player;
        cachedSkillX = skillX;
        cachedSkillGH = skillGH;
        cachedSlashDash = player != null ? player.GetComponent<PlayerSlashDashSkill>() : null;
        onPicked = onCompleted;
        clearedWaveContext = Mathf.Max(1, clearedWaveNumber);

        currentOffers = BuildOffers(clearedWaveContext);
        selecting = true;
        selectionStartedAt = Time.unscaledTime;

        if (pauseDuringSelection)
            Time.timeScale = 0f;

        RefreshUi();
        SetPanel(true);
    }

    WaveBonusOffer[] BuildOffers(int clearedWave)
    {
        RefreshCachedSkillRefs();
        var gates = cachedPlayer != null ? cachedPlayer.GetComponent<PlayerSkillUnlocks>() : null;

        // 웨이브 1: 스킬 없음, 스탯만 3개 (4종 중 3종)
        if (clearedWave <= 1)
            return BuildThreeRandomStats();

        // 웨이브 2: 스킬 칸 1개 필수
        if (clearedWave == 2)
            return BuildWithForcedSkillSlot(gates, clearedWave, forceSkill: true);

        // 웨이브 3+: 확률로 스킬 칸 1개
        bool skillSlot = gates != null && UnityEngine.Random.value < skillSlotChanceWave3Plus;
        return BuildWithForcedSkillSlot(gates, clearedWave, forceSkill: skillSlot);
    }

    WaveBonusOffer[] BuildThreeRandomStats()
    {
        var types = new List<StatOfferKind>
        {
            StatOfferKind.MaxHealthPlus20,
            StatOfferKind.MaxStaminaPlus15,
            StatOfferKind.MoveSpeedPlus5Pct,
            StatOfferKind.AttackSpeedPlus5Pct
        };
        Shuffle(types);
        return new[]
        {
            WaveBonusOffer.Stat(types[0]),
            WaveBonusOffer.Stat(types[1]),
            WaveBonusOffer.Stat(types[2])
        };
    }

    WaveBonusOffer[] BuildWithForcedSkillSlot(PlayerSkillUnlocks gates, int clearedWave, bool forceSkill)
    {
        WaveBonusOffer[] slots = new WaveBonusOffer[3];
        var statPool = NewShuffledFullStatList();

        if (!forceSkill || gates == null || !TryPickRandomSkillOffer(gates, clearedWave, out WaveBonusOffer skillOffer))
        {
            if (forceSkill && gates != null)
                skillOffer = BuildFallbackSkillOffer(gates, clearedWave);
            else
                return BuildThreeRandomStats();
        }

        int skillIndex = UnityEngine.Random.Range(0, 3);
        slots[skillIndex] = skillOffer;

        int statIdx = 0;
        for (int i = 0; i < 3; i++)
        {
            if (i == skillIndex) continue;
            slots[i] = WaveBonusOffer.Stat(statPool[statIdx % statPool.Count]);
            statIdx++;
        }

        return slots;
    }

    static List<StatOfferKind> NewShuffledFullStatList()
    {
        var types = new List<StatOfferKind>
        {
            StatOfferKind.MaxHealthPlus20,
            StatOfferKind.MaxStaminaPlus15,
            StatOfferKind.MoveSpeedPlus5Pct,
            StatOfferKind.AttackSpeedPlus5Pct
        };
        Shuffle(types);
        return types;
    }

    bool TryPickRandomSkillOffer(PlayerSkillUnlocks gates, int clearedWave, out WaveBonusOffer offer)
    {
        offer = default;
        var pool = new List<(SkillOfferKind kind, SkillTier tier)>();
        if (cachedSlashDash != null)
            pool.Add((SkillOfferKind.SlashDash, SkillTierUtil.RollTier(clearedWave)));
        if (cachedSkillX != null)
            pool.Add((SkillOfferKind.SkillX, SkillTier.Common));
        if (cachedSkillGH != null)
            pool.Add((SkillOfferKind.DualGH, SkillTier.Common));

        if (pool.Count == 0) return false;

        var pick = pool[UnityEngine.Random.Range(0, pool.Count)];
        offer = WaveBonusOffer.Skill(pick.kind, pick.tier);
        return true;
    }

    /// 모든 스킬이 열린 뒤에는 랜덤 강화로 스킬 칸을 채움.
    WaveBonusOffer BuildFallbackSkillOffer(PlayerSkillUnlocks gates, int clearedWave)
    {
        var picks = new List<(SkillOfferKind k, SkillTier t)>();
        if (cachedSlashDash != null && gates.slashDashUnlocked)
            picks.Add((SkillOfferKind.SlashDash, SkillTierUtil.RollTier(clearedWave)));
        if (cachedSkillX != null && gates.skillXUnlocked)
            picks.Add((SkillOfferKind.SkillX, SkillTier.Common));
        if (cachedSkillGH != null && gates.dualGHUnlocked)
            picks.Add((SkillOfferKind.DualGH, SkillTier.Common));

        if (picks.Count > 0)
        {
            var p = picks[UnityEngine.Random.Range(0, picks.Count)];
            return WaveBonusOffer.Skill(p.k, p.t);
        }

        if (cachedSlashDash != null)
            return WaveBonusOffer.Skill(SkillOfferKind.SlashDash, SkillTierUtil.RollTier(clearedWave));
        if (cachedSkillX != null)
            return WaveBonusOffer.Skill(SkillOfferKind.SkillX, SkillTier.Common);
        if (cachedSkillGH != null)
            return WaveBonusOffer.Skill(SkillOfferKind.DualGH, SkillTier.Common);

        return WaveBonusOffer.Stat(StatOfferKind.MaxHealthPlus20);
    }

    void RefreshCachedSkillRefs()
    {
        if (cachedPlayer == null)
            cachedPlayer = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        if (cachedPlayer == null) return;
        if (cachedSkillX == null) cachedSkillX = cachedPlayer.GetComponent<PlayerSkillX>();
        if (cachedSkillGH == null) cachedSkillGH = cachedPlayer.GetComponent<PlayerDualSkillsGH>();
        if (cachedSlashDash == null) cachedSlashDash = cachedPlayer.GetComponent<PlayerSlashDashSkill>();
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, list.Count);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void Pick(int optionIndex)
    {
        if (!selecting || currentOffers == null || optionIndex < 0 || optionIndex >= currentOffers.Length) return;

        ApplyOffer(currentOffers[optionIndex]);

        selecting = false;
        SetPanel(false);
        if (pauseDuringSelection)
            Time.timeScale = 1f;

        Action callback = onPicked;
        onPicked = null;
        callback?.Invoke();
    }

    void ApplyOffer(WaveBonusOffer offer)
    {
        RefreshCachedSkillRefs();

        if (offer.isSkill)
        {
            ApplySkillOffer(offer);
            return;
        }

        if (cachedPlayer == null)
            cachedPlayer = FindAnyObjectByType<PlayerController>();
        if (cachedPlayer == null) return;

        switch (offer.stat)
        {
            case StatOfferKind.MaxHealthPlus20:
                cachedPlayer.IncreaseMaxHealth(20);
                cachedPlayer.Heal(25);
                break;
            case StatOfferKind.MaxStaminaPlus15:
                cachedPlayer.IncreaseMaxStamina(15f);
                break;
            case StatOfferKind.MoveSpeedPlus5Pct:
                cachedPlayer.moveSpeed *= 1.05f;
                break;
            case StatOfferKind.AttackSpeedPlus5Pct:
                cachedPlayer.AddAttackSpeedBonusPercent(5f);
                break;
        }
    }

    void ApplySkillOffer(WaveBonusOffer offer)
    {
        if (cachedPlayer == null)
            cachedPlayer = FindAnyObjectByType<PlayerController>();

        PlayerSkillUnlocks gates = cachedPlayer != null ? cachedPlayer.GetComponent<PlayerSkillUnlocks>() : null;
        if (gates == null && cachedPlayer != null)
            gates = cachedPlayer.gameObject.AddComponent<PlayerSkillUnlocks>();

        switch (offer.skill)
        {
            case SkillOfferKind.SlashDash:
                gates.UnlockOrUpgradeSlashDash(offer.slashTier);
                break;
            case SkillOfferKind.SkillX:
                gates.UnlockOrUpgradeSkillX();
                break;
            case SkillOfferKind.DualGH:
                gates.UnlockOrUpgradeDualGH();
                break;
        }
    }

    void RefreshUi()
    {
        if (titleText != null)
            titleText.text = $"Wave {clearedWaveContext} — 보상 선택";

        if (option1Text != null) option1Text.text = $"[1] {GetOptionLabel(currentOffers[0])}";
        if (option2Text != null) option2Text.text = $"[2] {GetOptionLabel(currentOffers[1])}";
        if (option3Text != null) option3Text.text = $"[3] {GetOptionLabel(currentOffers[2])}";

        if (helpText != null)
            helpText.text = $"1 / 2 / 3 선택 (약 {Mathf.CeilToInt(autoPickSeconds)}초 후 자동)";
    }

    public static string GetOptionLabel(WaveBonusOffer offer)
    {
        if (!offer.isSkill)
        {
            return offer.stat switch
            {
                StatOfferKind.MaxHealthPlus20 => "체력 +20 · 즉시 회복 +25",
                StatOfferKind.MaxStaminaPlus15 => "최대 스태미나 +15",
                StatOfferKind.MoveSpeedPlus5Pct => "이동 속도 +5%",
                StatOfferKind.AttackSpeedPlus5Pct => "공격 속도 +5%",
                _ => offer.stat.ToString()
            };
        }

        bool up = SkillAlreadyHeld(offer);
        string upTag = up ? "강화 (Lv +1)" : "습득";

        return offer.skill switch
        {
            SkillOfferKind.SlashDash =>
                $"{SkillTierUtil.ShortKo(offer.slashTier)} 베기 (Q·돌진) [{upTag}]",
            SkillOfferKind.SkillX =>
                $"광역 베기 (X) [{upTag}]",
            SkillOfferKind.DualGH =>
                $"검기 · 회전 (G / H) [{upTag}]",
            _ => offer.skill.ToString()
        };
    }

    /// <summary>레이블 텍스트용 — Selection 시점 플레이어가 이미 해당 스킬을 가졌는지.</summary>
    static bool SkillAlreadyHeld(WaveBonusOffer offer)
    {
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc == null) return false;
        var g = pc.GetComponent<PlayerSkillUnlocks>();
        if (g == null) return false;
        return offer.skill switch
        {
            SkillOfferKind.SlashDash => g.slashDashUnlocked,
            SkillOfferKind.SkillX => g.skillXUnlocked,
            SkillOfferKind.DualGH => g.dualGHUnlocked,
            _ => false
        };
    }

    void SetPanel(bool active)
    {
        if (panelRoot != null)
            panelRoot.SetActive(active);
    }
}
