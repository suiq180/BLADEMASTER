using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum StatOfferKind
{
    MaxHealthPlus20,
    MaxStaminaPlus15,
    MoveSpeedPlus5Pct,
    AttackSpeedPlus5Pct,
    HpRegenPlus1PerSec,
    DamageAbsorbPlus3,
    IncomingDamageDown5Pct,
    StaminaCostDown10Pct,
    AttackDamagePlus4,
    // 전투밸런스 기획서 §5.1 신규 스탯(2026-11-04). 직렬화 호환을 위해 항상 끝에 추가.
    CritChancePlus5Pct,
    CritDamagePlus20Pct,
    PenetrationPlus8Pct,
    // 2026-11-23: 인벤토리 최대 칸 +1. 칸을 차지하지 않는 즉시 보상(Pick 참고).
    InventorySlotPlus1
}

public enum SkillOfferKind
{
    SlashDash,
    BladeBolt,
    CrossSlash,
    BladeStorm
}

[Serializable]
public struct WaveBonusOffer
{
    public bool isSkill;
    public StatOfferKind stat;
    public SkillOfferKind skill;
    public SkillTier skillTier;

    public static WaveBonusOffer Stat(StatOfferKind k) =>
        new WaveBonusOffer { isSkill = false, stat = k };

    public static WaveBonusOffer Skill(SkillOfferKind k, SkillTier tier) =>
        new WaveBonusOffer { isSkill = true, skill = k, skillTier = tier };
}

/// <summary>웨이브 클리어 후 3택1 보상 · Q/W/E/R 스킬·스탯 · 인벤토리(스탯 전용) 연동.</summary>
public class WaveBonusManager : MonoBehaviour
{
    public static WaveBonusManager Instance { get; private set; }

    [Header("레벨 4+ 스킬 칸")]
    [FormerlySerializedAs("skillSlotChanceWave3Plus")]
    [Tooltip("3칸 중 하나가 스킬(또는 강화) 후보가 될 확률. 레벨 2는 스탯만, 레벨 3은 첫 스킬(Q) 확정.")]
    [Range(0f, 1f)] public float skillSlotChanceWave4Plus = 0.3f;

    [Header("선택 동작")]
    public bool pauseDuringSelection = true;
    [Tooltip("아무것도 안 고르면 자동 선택되기까지의 시간(초). S6: 10 → 6으로 단축.")]
    public float autoPickSeconds = 6f;

    public bool IsSelecting => selecting;

    bool selecting;
    bool isLevelUpContext;
    float selectionStartedAt;
    WaveBonusOffer[] currentOffers;
    Action onPicked;
    int clearedWaveContext;

    PlayerController cachedPlayer;
    PlayerDualSkillsGH cachedBladeStorm;
    PlayerSlashDashSkill cachedSlashDash;
    PlayerBladeBoltSkill cachedBladeBolt;
    PlayerCrossSlashSkill cachedCrossSlash;

    // 런타임 uGUI 선택 패널 (M4: 기존 IMGUI OnGUI 대체).
    GameObject uiRoot;
    TMP_Text uiHeaderText;
    TMP_Text uiSubText;
    readonly Button[] uiButtons = new Button[3];
    readonly TMP_Text[] uiButtonLabels = new TMP_Text[3];
    readonly Image[] uiButtonAccents = new Image[3];

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        RunInventoryManager.Ensure();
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

        if (!selecting) return;

        RefreshSubText();

        if (Time.unscaledTime - selectionStartedAt >= EffectiveAutoPickSeconds)
            Pick(UnityEngine.Random.Range(0, 3));
    }

    /// <summary>런의 첫 선택(레벨 3, 처음 보는 Q 습득 화면 — BuildOffers가 첫 스킬을 보장하는 레벨)은
    /// 처음 보는 UI를 읽을 시간을 더 준다. 이후 선택은 S6에서 정한 6초를 그대로 유지.
    /// 2026-10-07 버그수정(코드 리뷰): 첫 스킬 보장 레벨이 2→3으로 바뀐 뒤 이 임계값이
    /// 안 따라와서, 정작 늘어난 시간을 줘야 할 레벨3 화면이 짧은 기본 시간을 쓰고 있었음.</summary>
    float EffectiveAutoPickSeconds =>
        AttractMode.Active ? 1f   // 어트랙트 데모: 1초 만에 자동 선택
        : StageTestLevelBoost.AutoPickRewards ? 0f   // 맵 테스트 시작 부스트: 바로 자동 선택
        : Mathf.Max(1f, clearedWaveContext <= 3 ? Mathf.Max(autoPickSeconds, 12f) : autoPickSeconds);

    public static WaveBonusManager Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("[WaveBonusManager]");
        return go.AddComponent<WaveBonusManager>();
    }

    /// <param name="clearedWaveNumber">방금 클리어한 웨이브 번호 (1부터). 스킬 테스트 씬 등에서 사용.</param>
    public void BeginSelection(PlayerController player, PlayerDualSkillsGH bladeStorm, int clearedWaveNumber, Action onCompleted)
        => BeginInternal(player, bladeStorm, Mathf.Max(1, clearedWaveNumber), false, onCompleted);

    /// <param name="playerLevel">방금 도달한 플레이어 레벨. 레벨은 2부터 보상이 발생(레벨 2 = 첫 스킬 Q).</param>
    public void BeginLevelUpSelection(PlayerController player, PlayerDualSkillsGH bladeStorm, int playerLevel, Action onCompleted)
        => BeginInternal(player, bladeStorm, Mathf.Max(2, playerLevel), true, onCompleted);

    void BeginInternal(PlayerController player, PlayerDualSkillsGH bladeStorm, int progressContext, bool levelUp, Action onCompleted)
    {
        if (selecting)
        {
            // 재진입: 이미 선택이 진행 중. 새 콜백을 조용히 버리면 이를 기다리는 진행 로직
            // (예: RunLevelController.TryShowNext, StageManager.isTransitioning)이 영구히 멈춘다.
            // 경고를 남기고 즉시 콜백을 호출해 최소한 진행이 막히지 않게 한다.
            Debug.LogWarning("[WaveBonusManager] Begin*Selection called while a selection is already active — invoking the new callback immediately so progression does not stall.");
            onCompleted?.Invoke();
            return;
        }

        cachedPlayer = player;
        cachedBladeStorm = bladeStorm;
        cachedSlashDash = player != null ? player.GetComponent<PlayerSlashDashSkill>() : null;
        cachedBladeBolt = player != null ? player.GetComponent<PlayerBladeBoltSkill>() : null;
        cachedCrossSlash = player != null ? player.GetComponent<PlayerCrossSlashSkill>() : null;

        onPicked = onCompleted;
        isLevelUpContext = levelUp;
        clearedWaveContext = progressContext;

        currentOffers = BuildOffers(clearedWaveContext);
        selecting = true;
        selectionStartedAt = Time.unscaledTime;

        if (pauseDuringSelection)
            Time.timeScale = 0f;

        EnsureUi();
        PopulateUi();
        ShowUi(true);
    }

    WaveBonusOffer[] BuildOffers(int clearedWave)
    {
        RefreshCachedSkillRefs();

        // 2026-09-30 확률 곡선 조정(사용자 요청): 레벨 2는 스탯만, 레벨 3에 첫 스킬(Q) 확정 지급,
        // 레벨 4부터는 스킬 후보가 낮은 확률(기본 10%)로만 섞인다.
        if (clearedWave <= 2)
            return BuildThreeRandomStats();

        if (clearedWave == 3)
            return BuildFirstSkillGuaranteedOffers();

        if (UnityEngine.Random.value < skillSlotChanceWave4Plus)
            return BuildOneSkillPlusTwoStats(SkillTierUtil.RollTier(clearedWave));

        return BuildThreeRandomStats();
    }

    /// <summary>첫 스킬 확정 지급(레벨 3): Q(교차 베기) 스킬 1칸 + 스탯 2칸. 컴포넌트 없을 때만 기존 랜덤 1스킬+2스탯으로 폴백.</summary>
    WaveBonusOffer[] BuildFirstSkillGuaranteedOffers()
    {
        RefreshCachedSkillRefs();
        if (cachedCrossSlash == null)
            return BuildOneSkillPlusTwoStats(SkillTier.Common);

        WaveBonusOffer qSkill = WaveBonusOffer.Skill(SkillOfferKind.CrossSlash, SkillTier.Common);
        WaveBonusOffer[] slots = new WaveBonusOffer[3];
        var taken = new bool[3];
        var positions = new List<int> { 0, 1, 2 };
        Shuffle(positions);
        int skillPos = positions[0];
        slots[skillPos] = qSkill;
        taken[skillPos] = true;

        var statPool = NewShuffledFullStatList();
        int statIdx = 0;
        for (int i = 0; i < 3; i++)
        {
            if (taken[i]) continue;
            slots[i] = WaveBonusOffer.Stat(statPool[statIdx % statPool.Count]);
            statIdx++;
        }

        return slots;
    }

    /// <summary>3칸 중 스킬 1칸 + 스탯 2칸. 미획득 스킬이 없으면 스탯 3칸.</summary>
    WaveBonusOffer[] BuildOneSkillPlusTwoStats(SkillTier skillTier)
    {
        RefreshCachedSkillRefs();
        var usedKinds = new HashSet<SkillOfferKind>();
        if (!TryPickRandomSkillOffer(usedKinds, skillTier, out WaveBonusOffer sk))
            return BuildThreeRandomStats();

        WaveBonusOffer[] slots = new WaveBonusOffer[3];
        var positions = new List<int> { 0, 1, 2 };
        Shuffle(positions);
        int skillPos = positions[0];
        slots[skillPos] = sk;

        var statPool = NewShuffledFullStatList();
        int statIdx = 0;
        for (int i = 0; i < 3; i++)
        {
            if (i == skillPos) continue;
            slots[i] = WaveBonusOffer.Stat(statPool[statIdx % statPool.Count]);
            statIdx++;
        }

        return slots;
    }

    WaveBonusOffer[] BuildThreeRandomStats()
    {
        var statPool = NewShuffledFullStatList();
        return new[]
        {
            WaveBonusOffer.Stat(statPool[0]),
            WaveBonusOffer.Stat(statPool[1 % statPool.Count]),
            WaveBonusOffer.Stat(statPool[2 % statPool.Count])
        };
    }

    static readonly StatOfferKind[] AllStats =
    {
        StatOfferKind.MaxHealthPlus20,
        StatOfferKind.MaxStaminaPlus15,
        StatOfferKind.MoveSpeedPlus5Pct,
        StatOfferKind.AttackSpeedPlus5Pct,
        StatOfferKind.HpRegenPlus1PerSec,
        StatOfferKind.DamageAbsorbPlus3,
        StatOfferKind.IncomingDamageDown5Pct,
        StatOfferKind.StaminaCostDown10Pct,
        StatOfferKind.AttackDamagePlus4,
        StatOfferKind.CritChancePlus5Pct,
        StatOfferKind.CritDamagePlus20Pct,
        StatOfferKind.PenetrationPlus8Pct,
        StatOfferKind.InventorySlotPlus1
    };

    /// 스탯 후보를 가중치 비복원 추출 순서로 돌려준다(§5.1 등장 레벨, §5.3 가중치, 상한 도달 스탯 제외).
    /// 앞에서부터 쓰면 한 번의 3택 안에서 같은 스탯이 두 번 나오지 않는다.
    List<StatOfferKind> NewShuffledFullStatList()
    {
        var pool = new List<StatOfferKind>();
        var weights = new List<float>();
        foreach (StatOfferKind k in AllStats)
        {
            float w = StatOfferWeight(k);
            if (w <= 0f) continue;
            pool.Add(k);
            weights.Add(w);
        }

        // 후보가 3개 미만이면(거의 모든 스탯이 상한) 상한 무시하고 기본 스탯으로 채운다.
        if (pool.Count < 3)
        {
            foreach (StatOfferKind k in AllStats)
            {
                if (pool.Contains(k) || !IsStatUnlocked(k)) continue;
                // 인벤 칸은 상한이면 골라도 아무 일도 안 일어나므로 채우기용으로도 쓰지 않는다.
                if (k == StatOfferKind.InventorySlotPlus1 && IsStatCapped(k)) continue;
                pool.Add(k);
                weights.Add(1f);
            }
        }

        var ordered = new List<StatOfferKind>(pool.Count);
        while (pool.Count > 0)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++) total += weights[i];
            float roll = UnityEngine.Random.value * total;
            int pick = weights.Count - 1;
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0f) { pick = i; break; }
            }
            ordered.Add(pool[pick]);
            pool.RemoveAt(pick);
            weights.RemoveAt(pick);
        }
        return ordered;
    }

    static bool IsStatUnlocked(StatOfferKind k)
    {
        var s = CombatBalanceConfig.Active.stats;
        return k switch
        {
            StatOfferKind.CritChancePlus5Pct => RunLevelState.Level >= s.critChanceUnlockLevel,
            StatOfferKind.CritDamagePlus20Pct => RunLevelState.Level >= s.critDamageUnlockLevel,
            StatOfferKind.PenetrationPlus8Pct => RunLevelState.Level >= s.penetrationUnlockLevel,
            // 스킬 테스트 샌드박스는 인벤토리를 안 쓰므로(바 숨김) 후보에서 뺀다.
            StatOfferKind.InventorySlotPlus1 => !SkillTestSession.FreezeWaveProgression
                                                && RunLevelState.Level >= s.inventorySlotUnlockLevel,
            _ => true
        };
    }

    bool IsStatCapped(StatOfferKind k)
    {
        // 인벤 칸 상한은 플레이어가 아니라 런 인벤토리 상태로 판정.
        if (k == StatOfferKind.InventorySlotPlus1) return RunInventoryState.IsSlotCapacityCapped;
        if (cachedPlayer == null) return false;
        return k switch
        {
            StatOfferKind.CritChancePlus5Pct => cachedPlayer.IsCritChanceCapped,
            StatOfferKind.PenetrationPlus8Pct => cachedPlayer.IsPenetrationCapped,
            StatOfferKind.AttackSpeedPlus5Pct => cachedPlayer.IsAttackSpeedCapped,
            StatOfferKind.MoveSpeedPlus5Pct => cachedPlayer.IsMoveSpeedCapped,
            _ => false
        };
    }

    /// 0이면 후보에서 뺀다.
    float StatOfferWeight(StatOfferKind k)
    {
        if (!IsStatUnlocked(k) || IsStatCapped(k)) return 0f;
        var s = CombatBalanceConfig.Active.stats;
        switch (k)
        {
            case StatOfferKind.AttackDamagePlus4:
            case StatOfferKind.CritChancePlus5Pct:
            case StatOfferKind.PenetrationPlus8Pct:
            case StatOfferKind.AttackSpeedPlus5Pct:
                return s.weightAttack;
            case StatOfferKind.CritDamagePlus20Pct:
                // 치명 확률을 1스택 이상 가졌으면 가중치 2배
                return s.weightAttack * (cachedPlayer != null && cachedPlayer.HasCritChanceStat ? 2f : 1f);
            case StatOfferKind.MaxHealthPlus20:
            case StatOfferKind.IncomingDamageDown5Pct:
            case StatOfferKind.DamageAbsorbPlus3:
            case StatOfferKind.HpRegenPlus1PerSec:
                return s.weightSurvival;
            default:
                // 유틸: 이동 속도·최대 스태미나·스태미나 소모·인벤토리 칸 +1
                return s.weightUtility;
        }
    }

    bool TryPickRandomSkillOffer(HashSet<SkillOfferKind> excludeKinds, SkillTier tier, out WaveBonusOffer offer)
    {
        offer = default;
        var pool = new List<SkillOfferKind>();
        TryAddOfferableSkill(pool, excludeKinds, SkillOfferKind.SlashDash, cachedSlashDash != null);
        TryAddOfferableSkill(pool, excludeKinds, SkillOfferKind.BladeBolt, cachedBladeBolt != null);
        TryAddOfferableSkill(pool, excludeKinds, SkillOfferKind.CrossSlash, cachedCrossSlash != null);
        TryAddOfferableSkill(pool, excludeKinds, SkillOfferKind.BladeStorm, cachedBladeStorm != null);

        if (pool.Count == 0) return false;

        SkillOfferKind kind = pool[UnityEngine.Random.Range(0, pool.Count)];
        // R(검기난무)은 전설 등급만 존재
        offer = WaveBonusOffer.Skill(kind, kind == SkillOfferKind.BladeStorm ? SkillTier.Legendary : tier);
        return true;
    }

    static void TryAddOfferableSkill(List<SkillOfferKind> pool, HashSet<SkillOfferKind> excludeKinds, SkillOfferKind kind, bool hasComponent)
    {
        if (!hasComponent || excludeKinds.Contains(kind)) return;
        pool.Add(kind);
    }

    void RefreshCachedSkillRefs()
    {
        if (cachedPlayer == null)
            cachedPlayer = FindAnyObjectByType<PlayerController>();
        if (cachedPlayer == null) return;

        if (cachedBladeStorm == null) cachedBladeStorm = cachedPlayer.GetComponent<PlayerDualSkillsGH>();
        if (cachedSlashDash == null) cachedSlashDash = cachedPlayer.GetComponent<PlayerSlashDashSkill>();
        if (cachedBladeBolt == null) cachedBladeBolt = cachedPlayer.GetComponent<PlayerBladeBoltSkill>();
        if (cachedCrossSlash == null) cachedCrossSlash = cachedPlayer.GetComponent<PlayerCrossSlashSkill>();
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

        WaveBonusOffer picked = currentOffers[optionIndex];
        selecting = false;
        ShowUi(false);

        // ApplyOffer가 해금 상태를 바꾸기 전에 "새로 습득"인지 먼저 판정해둔다(강화와 구분).
        bool isNewSkill = picked.isSkill && !SkillAlreadyHeld(picked);
        if (isNewSkill)
            SkillUnlockToast.Show($"{FormatOfferLabelFallback(picked)} 사용 가능!");

        // 2026-11-23 사용자 요청: 스킬은 인벤토리에 넣지 않는다. 한 번 배우면 런 끝까지 계속 쓰고(교체로 잃지 않음),
        // 다시 고르면 레벨·등급만 오른다. 인벤토리는 스탯 전용. 쿨타임은 인벤 바 아래 스킬 바(RunInventoryHud)에 표시.
        if (picked.isSkill || SkillTestSession.FreezeWaveProgression)
        {
            ApplyOffer(picked, cachedPlayer, cachedBladeStorm);
            CompletePick();
            return;
        }

        RunInventoryManager.Ensure();

        // 인벤토리 칸 +1(2026-11-23): 스택 증폭 규칙의 예외. 이 보상은 칸에 넣지 않고 즉시 최대 칸만 늘린다.
        // 이유: ① 칸을 하나 차지하면 +1칸이 실제로는 +0칸이 된다. ② "같은 스탯 재선택 = 그 칸 xN" 규칙에 태우면
        // 그 칸을 교체로 버릴 때 RevokeOffer로 칸을 다시 줄여야 하는데, 줄어든 칸에 든 보상을 어떻게 할지 꼬인다.
        // 그래서 재선택은 그냥 칸이 또 +1(상한까지)이고, 버릴 수도 없다.
        if (!picked.isSkill && picked.stat == StatOfferKind.InventorySlotPlus1)
        {
            ApplyOffer(picked, cachedPlayer, cachedBladeStorm);
            CompletePick();
            return;
        }

        // M-3c 스탯 스택 증폭(2026-10-28): 이미 보유한 스탯을 또 고르면 새 칸 대신 그 칸의 스택 +1,
        // 효과는 한 번 더 적용(= 기본효과 x 스택). 인벤이 가득 차 있어도 교체 화면 없이 바로 반영.
        if (!picked.isSkill && RunInventoryState.TryFindStatSlot(picked.stat, out int existingStatSlot))
        {
            RunInventoryState.AddStackAt(existingStatSlot);
            ApplyOffer(picked, cachedPlayer, cachedBladeStorm);
            CompletePick();
            return;
        }

        if (RunInventoryState.TryAddToFirstEmpty(picked, out _))
        {
            ApplyOffer(picked, cachedPlayer, cachedBladeStorm);
            CompletePick();
            return;
        }

        RunInventoryManager.Instance.BeginSwapAfterWavePick(picked, cachedPlayer, cachedBladeStorm, CompletePick);
    }

    /// <summary>웨이브 보상 UI·일시정지를 강제 종료(보스 웨이브 점프 등 디버그용). onCompleted 콜백은 호출하지 않습니다.</summary>
    public void ForceAbortSelection()
    {
        if (!selecting) return;
        selecting = false;
        onPicked = null;
        currentOffers = null;
        if (pauseDuringSelection)
            Time.timeScale = 1f;
        ShowUi(false);
    }

    void CompletePick()
    {
        if (pauseDuringSelection)
            Time.timeScale = 1f;

        Action callback = onPicked;
        onPicked = null;
        callback?.Invoke();
    }

    public static string FormatOfferLabel(WaveBonusOffer offer) => Instance != null
        ? Instance.FormatOfferLabelInstance(offer)
        : FormatOfferLabelFallback(offer);

    /// <summary>인벤토리 칸 표시 전용(2026-09-30) — [습득]/[강화] 대신 현재 레벨 숫자를 붙인다.
    /// 같은 스킬을 여러 번 고르면 칸은 하나로 유지되고 이 레벨 숫자만 올라간다.</summary>
    public static string FormatInventorySlotLabel(WaveBonusOffer offer) => Instance != null
        ? Instance.FormatInventorySlotLabelInstance(offer)
        : FormatOfferLabelFallback(offer);

    string FormatInventorySlotLabelInstance(WaveBonusOffer offer)
    {
        string baseLabel = FormatOfferLabelFallback(offer);
        if (!offer.isSkill) return baseLabel;

        int level = CurrentSkillLevel(offer.skill);
        return level > 0 ? $"{baseLabel} · Lv.{level}" : baseLabel;
    }

    int CurrentSkillLevel(SkillOfferKind kind)
    {
        PlayerController pc = cachedPlayer != null ? cachedPlayer : FindAnyObjectByType<PlayerController>();
        PlayerSkillUnlocks gates = pc != null ? pc.GetComponent<PlayerSkillUnlocks>() : null;
        if (gates == null) return 0;

        return kind switch
        {
            SkillOfferKind.SlashDash => gates.slashDashSkillLevel,
            SkillOfferKind.BladeBolt => gates.bladeBoltSkillLevel,
            SkillOfferKind.CrossSlash => gates.crossSlashSkillLevel,
            SkillOfferKind.BladeStorm => gates.bladeStormSkillLevel,
            _ => 0
        };
    }

    string FormatOfferLabelInstance(WaveBonusOffer offer)
    {
        if (!offer.isSkill)
        {
            // 보유 중인 스탯이면 고를 때 스택이 오른다는 걸 미리 보여준다.
            // (인벤 칸 +1은 칸에 안 들어가므로 TryFindStatSlot이 항상 false → 아래 기본 줄로 간다.)
            if (!SkillTestSession.FreezeWaveProgression && RunInventoryState.TryFindStatSlot(offer.stat, out int slot))
            {
                int stacks = RunInventoryState.GetSlot(slot).EffectiveStacks;
                return $"{FormatOfferLabelFallback(offer)}  <color=#FFD27A>[중첩 x{stacks} → x{stacks + 1}]</color>" + CappedTag(offer.stat) + PreviewLine(StatPreview(offer.stat));
            }

            return FormatOfferLabelFallback(offer) + CappedTag(offer.stat) + PreviewLine(StatPreview(offer.stat));
        }

        bool up = SkillAlreadyHeld(offer);
        string upTag = up ? "강화" : "습득";
        return $"{FormatOfferLabelFallback(offer)} [{upTag}]" + PreviewLine(SkillPreview(offer, up));
    }

    // ───────── 보완목록 UI-1: 3택 버튼 둘째 줄 "현재값 → 바뀐 값" ─────────

    static string PreviewLine(string text) =>
        string.IsNullOrEmpty(text) ? "" : $"\n<size=72%><color=#9FD3FF>{text}</color></size>";

    static string Arrow(string now, string next) => $"현재 {now} → {next}";
    static string Pct(float fraction) => $"{fraction * 100f:0.#}%";
    static string Minus(float percent) => percent < 0.05f ? "0%" : $"-{percent:0.#}%";

    /// 고르면 한 단위가 더해진 값(스택 증폭도 한 번 고를 때 한 단위씩 적용됨). 상한이면 "[최대]"만 보이므로 빈 문자열.
    string StatPreview(StatOfferKind k)
    {
        PlayerController pc = cachedPlayer != null ? cachedPlayer : FindAnyObjectByType<PlayerController>();
        if (pc == null || IsStatCapped(k)) return "";
        var s = CombatBalanceConfig.Active.stats;

        switch (k)
        {
            case StatOfferKind.MaxHealthPlus20: return Arrow($"{pc.maxHealth}", $"{pc.maxHealth + 20}");
            case StatOfferKind.MaxStaminaPlus15: return Arrow($"{pc.MaxStamina:0}", $"{pc.MaxStamina + 15f:0}");
            case StatOfferKind.MoveSpeedPlus5Pct:
                return Arrow($"+{pc.MoveSpeedBonusPercent:0}%", $"+{Mathf.Min(s.moveSpeedCap, pc.MoveSpeedBonusPercent + s.moveSpeedPerStack):0}%");
            case StatOfferKind.AttackSpeedPlus5Pct:
                return Arrow($"+{pc.AttackSpeedBonusPercent:0}%", $"+{Mathf.Min(s.attackSpeedCap, pc.AttackSpeedBonusPercent + s.attackSpeedPerStack):0}%");
            case StatOfferKind.HpRegenPlus1PerSec: return Arrow($"초당 {pc.HpRegenPerSecond:0.#}", $"{pc.HpRegenPerSecond + 1f:0.#}");
            case StatOfferKind.DamageAbsorbPlus3: return Arrow($"{pc.FlatDamageAbsorb}", $"{pc.FlatDamageAbsorb + s.absorbPerStack}");
            case StatOfferKind.IncomingDamageDown5Pct:
            {
                float now = pc.IncomingDamageReductionBonusPercent;
                return Arrow(Minus(now), Minus(100f - (100f - now) * s.damageTakenMultPerStack));   // 곱연산
            }
            case StatOfferKind.StaminaCostDown10Pct:
            {
                float now = pc.StaminaCostReductionBonusPercent;
                return Arrow(Minus(now), Minus(100f - (100f - now) * s.staminaCostMultPerStack));    // 곱연산
            }
            case StatOfferKind.AttackDamagePlus4: return Arrow($"공격력 {pc.AttackPower}", $"{pc.AttackPower + s.attackPerStack}");
            case StatOfferKind.CritChancePlus5Pct:
                return Arrow(Pct(pc.CritChance), Pct(Mathf.Min(s.critChanceCap, pc.CritChance + s.critChancePerStack)));
            case StatOfferKind.CritDamagePlus20Pct: return Arrow(Pct(pc.CritDamage), Pct(pc.CritDamage + s.critDamagePerStack));
            case StatOfferKind.PenetrationPlus8Pct:
                return Arrow(Pct(pc.DefensePenetration), Pct(Mathf.Min(s.penetrationCap, pc.DefensePenetration + s.penetrationPerStack)));
            case StatOfferKind.InventorySlotPlus1:
                return Arrow($"{RunInventoryState.SlotCount}칸", $"{RunInventoryState.SlotCount + 1}칸 (최대 {RunInventoryState.SlotCap}칸)");
        }
        return "";
    }

    /// 스킬: 데미지 계수(공격력 대비 %, 등급·레벨 배율 포함). 처음 얻으면 한 줄 설명.
    string SkillPreview(WaveBonusOffer offer, bool held)
    {
        var sk = CombatBalanceConfig.Active.skills;
        (float coef, string unit, string desc) = offer.skill switch
        {
            SkillOfferKind.CrossSlash => (sk.qCoef, "/축", "주변을 X자로 두 번 베는 근거리 광역"),
            SkillOfferKind.BladeBolt => (sk.wCoef, "", "적을 꿰뚫고 날아가는 원거리 검기"),
            SkillOfferKind.SlashDash => (sk.eCoef, "/타", "앞으로 돌진하며 베고 출혈을 남김"),
            SkillOfferKind.BladeStorm => (sk.rCoef, "/틱", "주변에 검기를 5번 몰아침"),
            _ => (0f, "", "")
        };
        if (coef <= 0f) return "";

        // R은 늘 전설로 계산(PlayerSkillUnlocks.UnlockOrUpgradeBladeStorm)
        SkillTier offered = offer.skill == SkillOfferKind.BladeStorm ? SkillTier.Legendary : offer.skillTier;
        if (!held)
            return $"{desc} · 데미지 {coef * CombatBalance.TierMultiplier(offered) * 100f:0}%{unit}";

        int level = CurrentSkillLevel(offer.skill);
        SkillTier now = CurrentSkillTier(offer.skill);
        SkillTier next = SkillTierUtil.TierRank(offered) > SkillTierUtil.TierRank(now) ? offered : now;
        float nowPct = coef * CombatBalance.TierMultiplier(now) * CombatBalance.LevelMultiplier(level) * 100f;
        float nextPct = coef * CombatBalance.TierMultiplier(next) * CombatBalance.LevelMultiplier(level + 1) * 100f;
        return $"데미지 {nowPct:0}% → {nextPct:0}%{unit} · Lv.{level} → {level + 1}";
    }

    SkillTier CurrentSkillTier(SkillOfferKind kind)
    {
        PlayerController pc = cachedPlayer != null ? cachedPlayer : FindAnyObjectByType<PlayerController>();
        PlayerSkillUnlocks gates = pc != null ? pc.GetComponent<PlayerSkillUnlocks>() : null;
        if (gates == null) return SkillTier.Common;
        return kind switch
        {
            SkillOfferKind.SlashDash => gates.slashDashTier,
            SkillOfferKind.BladeBolt => gates.bladeBoltTier,
            SkillOfferKind.CrossSlash => gates.crossSlashTier,
            SkillOfferKind.BladeStorm => SkillTier.Legendary,
            _ => SkillTier.Common
        };
    }

    string CappedTag(StatOfferKind k) => IsStatCapped(k) ? "  <color=#9AA4B2>[최대]</color>" : "";

    static string FormatOfferLabelFallback(WaveBonusOffer offer)
    {
        if (!offer.isSkill)
        {
            return offer.stat switch
            {
                StatOfferKind.MaxHealthPlus20 => "체력 +20 · 즉시 회복 +25",
                StatOfferKind.MaxStaminaPlus15 => "최대 스태미나 +15",
                StatOfferKind.MoveSpeedPlus5Pct => "이동 속도 +5%",
                StatOfferKind.AttackSpeedPlus5Pct => "공격 속도 +5%",
                StatOfferKind.HpRegenPlus1PerSec => "초당 체력 회복 +1",
                StatOfferKind.DamageAbsorbPlus3 => "피해 흡수 +3",
                StatOfferKind.IncomingDamageDown5Pct => "받는 피해 -5%",
                StatOfferKind.StaminaCostDown10Pct => "스태미나 소모 -10%",
                StatOfferKind.AttackDamagePlus4 => "공격력 +3",
                StatOfferKind.CritChancePlus5Pct => "치명 확률 +5%",
                StatOfferKind.CritDamagePlus20Pct => "치명 피해 +20%",
                StatOfferKind.PenetrationPlus8Pct => "방어 관통 +8%",
                StatOfferKind.InventorySlotPlus1 => "인벤토리 칸 +1",
                _ => offer.stat.ToString()
            };
        }

        string tier = SkillTierUtil.ShortKo(offer.skillTier);
        return offer.skill switch
        {
            SkillOfferKind.SlashDash => $"{tier} 슬래시 대시 (E)",
            SkillOfferKind.BladeBolt => $"{tier} 원거리 검기 (W)",
            SkillOfferKind.CrossSlash => $"{tier} 교차 베기 (Q)",
            SkillOfferKind.BladeStorm => $"{tier} 검기난무 (R)",
            _ => offer.skill.ToString()
        };
    }

    public void ApplyOffer(WaveBonusOffer offer, PlayerController player, PlayerDualSkillsGH bladeStorm)
    {
        cachedPlayer = player;
        cachedBladeStorm = bladeStorm;
        RefreshCachedSkillRefs();

        if (offer.isSkill)
        {
            ApplySkillOffer(offer);
            return;
        }

        // 인벤 칸은 플레이어와 무관한 런 상태(플레이어 참조가 없어도 적용).
        if (offer.stat == StatOfferKind.InventorySlotPlus1)
        {
            RunInventoryState.TryAddBonusSlot();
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
                cachedPlayer.AddMoveSpeedBonusPercent(5f);
                break;
            case StatOfferKind.AttackSpeedPlus5Pct:
                cachedPlayer.AddAttackSpeedBonusPercent(5f);
                break;
            case StatOfferKind.HpRegenPlus1PerSec:
                cachedPlayer.AddHpRegenPerSecond(1f);
                break;
            case StatOfferKind.DamageAbsorbPlus3:
                cachedPlayer.AddFlatDamageAbsorb(3);
                break;
            case StatOfferKind.IncomingDamageDown5Pct:
                cachedPlayer.AddIncomingDamageReductionPercent(5f);
                break;
            case StatOfferKind.StaminaCostDown10Pct:
                cachedPlayer.AddStaminaCostReductionPercent(10f);
                break;
            case StatOfferKind.AttackDamagePlus4:
                cachedPlayer.AddAttack(CombatBalanceConfig.Active.stats.attackPerStack);   // 공격력 +3(평타·스킬 전부)
                break;
            case StatOfferKind.CritChancePlus5Pct:
                cachedPlayer.AddCritChance(CombatBalanceConfig.Active.stats.critChancePerStack);
                break;
            case StatOfferKind.CritDamagePlus20Pct:
                cachedPlayer.AddCritDamage(CombatBalanceConfig.Active.stats.critDamagePerStack);
                break;
            case StatOfferKind.PenetrationPlus8Pct:
                cachedPlayer.AddDefensePenetration(CombatBalanceConfig.Active.stats.penetrationPerStack);
                break;
        }
    }

    public void RevokeOffer(WaveBonusOffer offer, PlayerController player)
    {
        if (offer.isSkill)
            return;

        cachedPlayer = player ?? FindAnyObjectByType<PlayerController>();
        if (cachedPlayer == null) return;

        switch (offer.stat)
        {
            case StatOfferKind.MaxHealthPlus20:
                cachedPlayer.IncreaseMaxHealth(-20);
                break;
            case StatOfferKind.MaxStaminaPlus15:
                cachedPlayer.IncreaseMaxStamina(-15f);
                break;
            case StatOfferKind.MoveSpeedPlus5Pct:
                cachedPlayer.AddMoveSpeedBonusPercent(-5f);
                break;
            case StatOfferKind.AttackSpeedPlus5Pct:
                cachedPlayer.AddAttackSpeedBonusPercent(-5f);
                break;
            case StatOfferKind.HpRegenPlus1PerSec:
                cachedPlayer.AddHpRegenPerSecond(-1f);
                break;
            case StatOfferKind.DamageAbsorbPlus3:
                cachedPlayer.AddFlatDamageAbsorb(-3);
                break;
            case StatOfferKind.IncomingDamageDown5Pct:
                cachedPlayer.AddIncomingDamageReductionPercent(-5f);
                break;
            case StatOfferKind.StaminaCostDown10Pct:
                cachedPlayer.AddStaminaCostReductionPercent(-10f);
                break;
            case StatOfferKind.AttackDamagePlus4:
                cachedPlayer.AddAttack(-CombatBalanceConfig.Active.stats.attackPerStack);
                break;
            case StatOfferKind.CritChancePlus5Pct:
                cachedPlayer.AddCritChance(-CombatBalanceConfig.Active.stats.critChancePerStack);
                break;
            case StatOfferKind.CritDamagePlus20Pct:
                cachedPlayer.AddCritDamage(-CombatBalanceConfig.Active.stats.critDamagePerStack);
                break;
            case StatOfferKind.PenetrationPlus8Pct:
                cachedPlayer.AddDefensePenetration(-CombatBalanceConfig.Active.stats.penetrationPerStack);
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

        if (gates == null) return;

        switch (offer.skill)
        {
            case SkillOfferKind.SlashDash:
                gates.UnlockOrUpgradeSlashDash(offer.skillTier);
                break;
            case SkillOfferKind.BladeBolt:
                gates.UnlockOrUpgradeBladeBolt(offer.skillTier);
                break;
            case SkillOfferKind.CrossSlash:
                gates.UnlockOrUpgradeCrossSlash(offer.skillTier);
                break;
            case SkillOfferKind.BladeStorm:
                gates.UnlockOrUpgradeBladeStorm(offer.skillTier);
                break;
        }

        // 다음 스테이지에서 새 플레이어에 복원할 수 있게 저장(RunCarryState).
        RunCarryState.SaveSkills(gates);
    }

    void PopulateUi()
    {
        if (uiRoot == null) return;

        if (uiHeaderText != null)
            uiHeaderText.text = isLevelUpContext
                ? $"레벨 {clearedWaveContext} 달성 — 보상 1개 선택"
                : $"Wave {clearedWaveContext} 클리어 — 보상 1개 선택";

        for (int i = 0; i < 3; i++)
        {
            bool has = currentOffers != null && i < currentOffers.Length;
            if (uiButtons[i] != null)
                uiButtons[i].gameObject.SetActive(has);
            if (!has) continue;

            WaveBonusOffer offer = currentOffers[i];
            if (uiButtonLabels[i] != null)
                uiButtonLabels[i].text = $"<b>{i + 1}</b>   {FormatOfferLabelInstance(offer)}";
            if (uiButtonAccents[i] != null)
                uiButtonAccents[i].color = offer.isSkill ? SkillTierUtil.GetColor(offer.skillTier) : new Color(1f, 1f, 1f, 0.16f);
        }

        RefreshSubText();
    }

    int shownSubTextKey = -1;

    void RefreshSubText()
    {
        if (uiSubText == null) return;

        float left = Mathf.Max(0f, EffectiveAutoPickSeconds - (Time.unscaledTime - selectionStartedAt));
        // UI 최적화: 남은 초·인벤 수가 바뀔 때만 다시 씀(선택 중 매 프레임 문자열 생성 방지)
        int key = Mathf.CeilToInt(left) * 100 + RunInventoryState.OccupiedCount;
        if (key == shownSubTextKey && uiSubText.text.Length > 0) return;
        shownSubTextKey = key;
        string inv = SkillTestSession.FreezeWaveProgression
            ? ""
            : $"   ·   인벤 {RunInventoryState.OccupiedCount}/{RunInventoryState.SlotCount}";
        uiSubText.text = $"1 / 2 / 3 키 또는 클릭   ·   {Mathf.CeilToInt(left)}초 후 자동 선택{inv}";
    }

    static bool SkillAlreadyHeld(WaveBonusOffer offer)
    {
        if (!offer.isSkill) return false;

        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc == null) return false;

        PlayerSkillUnlocks g = pc.GetComponent<PlayerSkillUnlocks>();
        if (g == null) return false;

        return offer.skill switch
        {
            SkillOfferKind.SlashDash => g.slashDashUnlocked,
            SkillOfferKind.BladeBolt => g.bladeBoltUnlocked,
            SkillOfferKind.CrossSlash => g.crossSlashUnlocked,
            SkillOfferKind.BladeStorm => g.bladeStormUnlocked,
            _ => false
        };
    }

    void ShowUi(bool active)
    {
        if (uiRoot != null)
            uiRoot.SetActive(active);
    }

    // ── 런타임 uGUI 선택 패널 (M4) ──────────────────────────────────────────

    void EnsureUi()
    {
        if (uiRoot != null) return;

        EnsureEventSystem();

        TMP_FontAsset font = HudFontResolver.GetFont();

        var canvasGo = new GameObject("WaveBonusCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // GameHudRoot(50) 위, GameOverScreen(32000) 아래
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        uiRoot = canvasGo;

        // 전체 화면 딤
        var dim = NewUiChild(canvasGo.transform, "Dim", out RectTransform dimRt);
        Stretch(dimRt);
        var dimImg = dim.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.62f);
        dimImg.raycastTarget = true; // 뒤 클릭 차단

        // 중앙 패널
        var panel = NewUiChild(canvasGo.transform, "Panel", out RectTransform panelRt);
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(920f, 560f);
        panelRt.anchoredPosition = Vector2.zero;
        var panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.05f, 0.07f, 0.12f, 0.98f);

        var accentBar = NewUiChild(panel.transform, "TopAccent", out RectTransform accentRt);
        accentRt.anchorMin = new Vector2(0f, 1f);
        accentRt.anchorMax = new Vector2(1f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.sizeDelta = new Vector2(0f, 6f);
        accentRt.anchoredPosition = Vector2.zero;
        accentBar.AddComponent<Image>().color = new Color(0.35f, 0.95f, 1f, 1f);

        uiHeaderText = NewTmp(panel.transform, "Header", font, 40, FontStyles.Bold,
            TextAlignmentOptions.Center, new Color(0.55f, 0.95f, 1f));
        RectTransform hRt = uiHeaderText.rectTransform;
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.sizeDelta = new Vector2(-64f, 56f);
        hRt.anchoredPosition = new Vector2(0f, -28f);

        uiSubText = NewTmp(panel.transform, "Sub", font, 24, FontStyles.Normal,
            TextAlignmentOptions.Center, new Color(0.82f, 0.9f, 1f));
        RectTransform sRt = uiSubText.rectTransform;
        sRt.anchorMin = new Vector2(0f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(0.5f, 1f);
        sRt.sizeDelta = new Vector2(-64f, 34f);
        sRt.anchoredPosition = new Vector2(0f, -92f);

        float btnH = 118f;
        float btnGap = 16f;
        float firstY = -150f;
        for (int i = 0; i < 3; i++)
            BuildOptionButton(i, panel.transform, font, firstY - i * (btnH + btnGap), btnH);

        canvasGo.SetActive(false);
    }

    void BuildOptionButton(int index, Transform parent, TMP_FontAsset font, float topY, float height)
    {
        var go = NewUiChild(parent, $"Option{index + 1}", out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(-48f, height);
        rt.anchoredPosition = new Vector2(0f, topY);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.16f, 0.22f, 1f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.72f, 0.86f, 1f, 1f);
        colors.pressedColor = new Color(0.5f, 0.62f, 0.78f, 1f);
        colors.selectedColor = new Color(0.72f, 0.86f, 1f, 1f);
        colors.fadeDuration = 0.06f;
        btn.colors = colors;
        int captured = index;
        btn.onClick.AddListener(() => Pick(captured));
        go.AddComponent<ButtonHoverScale>().hoverScale = 1.02f;   // 보완목록 UI-11 (가로로 넓어 살짝만)

        // 좌측 등급 색 띠
        var accent = NewUiChild(go.transform, "Accent", out RectTransform accRt);
        accRt.anchorMin = new Vector2(0f, 0f);
        accRt.anchorMax = new Vector2(0f, 1f);
        accRt.pivot = new Vector2(0f, 0.5f);
        accRt.sizeDelta = new Vector2(8f, 0f);
        accRt.anchoredPosition = Vector2.zero;
        uiButtonAccents[index] = accent.AddComponent<Image>();
        uiButtonAccents[index].color = new Color(1f, 1f, 1f, 0.16f);

        var label = NewTmp(go.transform, "Label", font, 28, FontStyles.Bold,
            TextAlignmentOptions.Left, Color.white);
        RectTransform lRt = label.rectTransform;
        Stretch(lRt);
        lRt.offsetMin = new Vector2(30f, 6f);
        lRt.offsetMax = new Vector2(-20f, -6f);
        label.textWrappingMode = TextWrappingModes.Normal;
        uiButtonLabels[index] = label;

        uiButtons[index] = btn;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
            return;

        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(go);
    }

    static GameObject NewUiChild(Transform parent, string name, out RectTransform rt)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        rt = (RectTransform)go.transform;
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI NewTmp(Transform parent, string name, TMP_FontAsset font, float size, FontStyles style,
        TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }
}
