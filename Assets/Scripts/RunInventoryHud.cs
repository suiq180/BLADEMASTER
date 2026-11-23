using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>우상단 인벤토리 바(스탯 전용, 기본 5칸·최대 8칸) + 그 아래 스킬 바(Q/W/E/R).
/// 2026-11-23: 스킬은 인벤토리에 안 들어가므로(배우면 계속 사용) 쿨타임 오버레이는 스킬 바에서 보여 준다.</summary>
[DisallowMultipleComponent]
public class RunInventoryHud : MonoBehaviour
{
    // 2026-10-07 버그수정: 쿨타임 숫자가 작아서 안 보인다는 피드백 — 슬롯 전체를 1.5배로 확대.
    const float SlotSize = 81f;
    const float SlotGap = 9f;
    const float TopInset = 177f;
    const float RightInset = 21f;

    struct SlotView
    {
        public Image frame;
        public Image icon;
        public Image tierAccent;
        public Image cooldownFill;
        public TextMeshProUGUI cooldownText;
        public TextMeshProUGUI stackText;
    }

    GameObject barRoot;
    // 칸은 코드 최대치(8)만큼 미리 만들어 두고, 지금 칸 수만큼만 켠다(2026-11-23 인벤토리 칸 +1).
    SlotView[] slots = new SlotView[RunInventoryState.MaxSlotCount];
    readonly GameObject[] slotRoots = new GameObject[RunInventoryState.MaxSlotCount];
    RectTransform barRect;
    int shownSlotCount = -1;
    Sprite emptyFrameSprite;
    static Sprite s_whiteSprite;

    // F2 안 눌러도 쿨타임이 보이도록(사용자 요청, 2026-09-30) — 인벤 슬롯 위에 원형 쿨타임 오버레이.
    PlayerController cooldownPlayer;
    PlayerCrossSlashSkill cachedCrossSlash;
    PlayerBladeBoltSkill cachedBladeBolt;
    PlayerSlashDashSkill cachedSlashDash;
    PlayerDualSkillsGH cachedBladeStorm;
    PlayerSkillUnlocks cachedGates;

    // ── 스킬 바(배운 스킬만 표시, 오른쪽 정렬) ──
    static readonly SkillOfferKind[] SkillOrder =
        { SkillOfferKind.CrossSlash, SkillOfferKind.BladeBolt, SkillOfferKind.SlashDash, SkillOfferKind.BladeStorm };
    static readonly string[] SkillKeys = { "Q", "W", "E", "R" };
    GameObject skillBarRoot;
    RectTransform skillBarRect;
    readonly SlotView[] skillSlots = new SlotView[4];
    readonly GameObject[] skillSlotRoots = new GameObject[4];
    readonly int[] shownSkillState = { -1, -1, -1, -1 };   // 등급*1000 + 레벨, 0 = 미습득

    public void Rebuild(Transform hudRoot, TMP_FontAsset font)
    {
        if (barRoot != null)
            Destroy(barRoot);
        if (skillBarRoot != null)
            Destroy(skillBarRoot);

        emptyFrameSprite = InventoryOfferIcons.GetEmptySlotFrame();

        barRoot = new GameObject("InventoryBar", typeof(RectTransform));
        barRoot.transform.SetParent(hudRoot, false);

        RectTransform barRt = barRoot.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(1f, 1f);
        barRt.anchorMax = new Vector2(1f, 1f);
        barRt.pivot = new Vector2(1f, 1f);
        barRect = barRt;
        shownSlotCount = -1;
        ApplyBarWidth(RunInventoryState.SlotCount);
        barRt.anchoredPosition = new Vector2(-RightInset, -TopInset);

        var hlg = barRoot.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = SlotGap;
        hlg.childAlignment = TextAnchor.UpperRight;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.padding = new RectOffset(0, 0, 4, 0);

        for (int i = 0; i < RunInventoryState.MaxSlotCount; i++)
            slots[i] = CreateSlot(barRoot.transform, $"InvSlot_{i + 1}", (i + 1).ToString(), font, out slotRoots[i]);

        BuildSkillBar(hudRoot, font);
        RefreshAllSlots();
    }

    void BuildSkillBar(Transform hudRoot, TMP_FontAsset font)
    {
        skillBarRoot = new GameObject("SkillBar", typeof(RectTransform));
        skillBarRoot.transform.SetParent(hudRoot, false);
        skillBarRect = skillBarRoot.GetComponent<RectTransform>();
        skillBarRect.anchorMin = skillBarRect.anchorMax = new Vector2(1f, 1f);
        skillBarRect.pivot = new Vector2(1f, 1f);
        skillBarRect.anchoredPosition = new Vector2(-RightInset, -(TopInset + SlotSize + 8f + 10f));
        skillBarRect.sizeDelta = new Vector2(SlotSize, SlotSize + 8f);

        var hlg = skillBarRoot.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = SlotGap;
        hlg.childAlignment = TextAnchor.UpperRight;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.padding = new RectOffset(0, 0, 4, 0);

        for (int i = 0; i < SkillOrder.Length; i++)
        {
            skillSlots[i] = CreateSlot(skillBarRoot.transform, $"SkillSlot_{SkillKeys[i]}", SkillKeys[i], font, out skillSlotRoots[i]);
            skillSlotRoots[i].SetActive(false);
            shownSkillState[i] = -1;
        }
    }

    SlotView CreateSlot(Transform parent, string name, string cornerLabel, TMP_FontAsset font, out GameObject root)
    {
        root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);

        var le = root.AddComponent<LayoutElement>();
        le.minWidth = SlotSize;
        le.preferredWidth = SlotSize;
        le.minHeight = SlotSize;
        le.preferredHeight = SlotSize;

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(SlotSize, SlotSize);

        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(root.transform, false);
        Image frameImg = frame.GetComponent<Image>();
        frameImg.sprite = emptyFrameSprite;
        frameImg.type = Image.Type.Simple;
        frameImg.raycastTarget = false;
        Stretch(frame.GetComponent<RectTransform>());

        var accent = new GameObject("TierAccent", typeof(RectTransform), typeof(Image));
        accent.transform.SetParent(root.transform, false);
        Image accentImg = accent.GetComponent<Image>();
        accentImg.sprite = WhiteSprite();
        accentImg.type = Image.Type.Simple;
        accentImg.raycastTarget = false;
        accentImg.color = new Color(1f, 1f, 1f, 0f);
        RectTransform accentRt = accent.GetComponent<RectTransform>();
        accentRt.anchorMin = Vector2.zero;
        accentRt.anchorMax = Vector2.one;
        accentRt.offsetMin = new Vector2(2f, 2f);
        accentRt.offsetMax = new Vector2(-2f, -2f);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(root.transform, false);
        Image iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = emptyFrameSprite;
        iconImg.type = Image.Type.Simple;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.12f, 0.12f);
        iconRt.anchorMax = new Vector2(0.88f, 0.88f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;
        iconImg.enabled = false;

        // 원형 쿨타임 오버레이 — 아이콘 위에서 남은 쿨타임 비율만큼 어둡게 덮는다(시계 방향 소진).
        var cdGo = new GameObject("CooldownFill", typeof(RectTransform), typeof(Image));
        cdGo.transform.SetParent(root.transform, false);
        Image cdImg = cdGo.GetComponent<Image>();
        cdImg.sprite = WhiteSprite();
        cdImg.type = Image.Type.Filled;
        cdImg.fillMethod = Image.FillMethod.Radial360;
        cdImg.fillOrigin = (int)Image.Origin360.Top;
        cdImg.fillClockwise = true;
        cdImg.color = new Color(0f, 0f, 0f, 0.78f);
        cdImg.raycastTarget = false;
        cdImg.fillAmount = 0f;
        RectTransform cdRt = cdGo.GetComponent<RectTransform>();
        cdRt.anchorMin = iconRt.anchorMin;
        cdRt.anchorMax = iconRt.anchorMax;
        cdRt.offsetMin = Vector2.zero;
        cdRt.offsetMax = Vector2.zero;

        // 남은 쿨타임을 숫자로도 보여준다 — 원형 오버레이만으로는 직관성이 부족하다는 피드백(2026-09-30).
        var cdTextGo = new GameObject("CooldownText", typeof(RectTransform));
        cdTextGo.transform.SetParent(root.transform, false);
        var cdText = cdTextGo.AddComponent<TextMeshProUGUI>();
        cdText.font = font;
        cdText.fontSize = 30f;
        cdText.fontStyle = FontStyles.Bold;
        cdText.alignment = TextAlignmentOptions.Center;
        cdText.color = Color.white;
        cdText.outlineWidth = 0.25f;
        cdText.outlineColor = new Color(0f, 0f, 0f, 0.9f);
        cdText.raycastTarget = false;
        cdText.enabled = false;
        Stretch(cdTextGo.GetComponent<RectTransform>());

        var num = new GameObject("Index", typeof(RectTransform));
        num.transform.SetParent(root.transform, false);
        var numText = num.AddComponent<TextMeshProUGUI>();
        numText.font = font;
        numText.fontSize = 21f;
        numText.fontStyle = FontStyles.Bold;
        numText.alignment = TextAlignmentOptions.BottomRight;
        numText.color = new Color(0.65f, 0.75f, 0.88f, 0.9f);
        numText.text = cornerLabel;
        numText.raycastTarget = false;
        RectTransform numRt = num.GetComponent<RectTransform>();
        numRt.anchorMin = new Vector2(1f, 0f);
        numRt.anchorMax = new Vector2(1f, 0f);
        numRt.pivot = new Vector2(1f, 0f);
        numRt.anchoredPosition = new Vector2(-6f, 4f);
        numRt.sizeDelta = new Vector2(27f, 24f);

        // 스탯 스택 수(M-3c, 2026-10-28) — 같은 스탯을 2번 이상 골랐을 때만 좌상단에 xN.
        var stackGo = new GameObject("Stacks", typeof(RectTransform));
        stackGo.transform.SetParent(root.transform, false);
        var stackText = stackGo.AddComponent<TextMeshProUGUI>();
        stackText.font = font;
        stackText.fontSize = 22f;
        stackText.fontStyle = FontStyles.Bold;
        stackText.alignment = TextAlignmentOptions.TopLeft;
        stackText.color = new Color(1f, 0.82f, 0.48f, 1f);
        stackText.outlineWidth = 0.25f;
        stackText.outlineColor = new Color(0f, 0f, 0f, 0.9f);
        stackText.raycastTarget = false;
        stackText.enabled = false;
        RectTransform stackRt = stackGo.GetComponent<RectTransform>();
        stackRt.anchorMin = new Vector2(0f, 1f);
        stackRt.anchorMax = new Vector2(0f, 1f);
        stackRt.pivot = new Vector2(0f, 1f);
        stackRt.anchoredPosition = new Vector2(5f, -3f);
        stackRt.sizeDelta = new Vector2(48f, 26f);

        return new SlotView { frame = frameImg, icon = iconImg, tierAccent = accentImg, cooldownFill = cdImg, cooldownText = cdText, stackText = stackText };
    }

    void OnEnable()
    {
        RunInventoryState.Changed += OnInventoryChanged;
        RefreshAllSlots();
    }

    void OnDisable()
    {
        RunInventoryState.Changed -= OnInventoryChanged;
    }

    void OnInventoryChanged() => RefreshAllSlots();

    public void RefreshAllSlots()
    {
        if (slots == null || slots.Length == 0) return;

        bool hide = SkillTestSession.FreezeWaveProgression;
        if (barRoot != null)
            barRoot.SetActive(!hide);
        if (skillBarRoot != null)
            skillBarRoot.SetActive(!hide);   // 스킬 테스트 샌드박스는 자체 쿨타임 표시가 있음

        if (hide) return;

        int count = RunInventoryState.SlotCount;
        if (count != shownSlotCount)
        {
            shownSlotCount = count;
            for (int i = 0; i < slotRoots.Length; i++)
                if (slotRoots[i] != null) slotRoots[i].SetActive(i < count);
            ApplyBarWidth(count);
        }

        for (int i = 0; i < count; i++)
            RefreshSlot(i);
    }

    /// 바는 오른쪽 끝(pivot 1,1)에 붙어 있으므로 폭을 늘리면 바가 왼쪽으로 자라며 칸이 하나 더 보인다.
    void ApplyBarWidth(int count)
    {
        if (barRect == null) return;
        float totalW = count * SlotSize + (count - 1) * SlotGap;
        barRect.sizeDelta = new Vector2(totalW, SlotSize + 8f);
    }

    void RefreshSlot(int index)
    {
        SlotView slot = slots[index];
        if (slot.frame == null) return;

        RunInventoryState.InventoryEntry entry = RunInventoryState.GetSlot(index);
        if (!entry.occupied)
        {
            slot.frame.sprite = emptyFrameSprite;
            slot.frame.color = Color.white;
            slot.icon.enabled = false;
            slot.tierAccent.color = new Color(1f, 1f, 1f, 0f);
            if (slot.cooldownFill != null) slot.cooldownFill.fillAmount = 0f;
            if (slot.cooldownText != null) slot.cooldownText.enabled = false;
            if (slot.stackText != null) slot.stackText.enabled = false;
            return;
        }

        if (slot.stackText != null)
        {
            int stacks = entry.EffectiveStacks;
            slot.stackText.enabled = stacks > 1;
            slot.stackText.text = $"x{stacks}";
        }

        WaveBonusOffer offer = entry.offer;
        slot.icon.sprite = InventoryOfferIcons.Get(offer);
        slot.icon.enabled = true;
        slot.frame.sprite = emptyFrameSprite;
        slot.frame.color = Color.white;

        if (offer.isSkill)
        {
            Color tier = SkillTierUtil.GetColor(offer.skillTier);
            slot.tierAccent.color = new Color(tier.r, tier.g, tier.b, 0.42f);
        }
        else
        {
            slot.tierAccent.color = new Color(0.35f, 0.88f, 0.72f, 0.22f);
        }
    }

    /// <summary>플레이어 참조가 바뀌었을 때만 스킬 컴포넌트를 다시 캐시.</summary>
    public void SetPlayer(PlayerController pc)
    {
        if (pc == cooldownPlayer) return;
        cooldownPlayer = pc;
        cachedCrossSlash = pc != null ? pc.GetComponent<PlayerCrossSlashSkill>() : null;
        cachedBladeBolt = pc != null ? pc.GetComponent<PlayerBladeBoltSkill>() : null;
        cachedSlashDash = pc != null ? pc.GetComponent<PlayerSlashDashSkill>() : null;
        cachedBladeStorm = pc != null ? pc.GetComponent<PlayerDualSkillsGH>() : null;
        cachedGates = pc != null ? pc.GetComponent<PlayerSkillUnlocks>() : null;
        for (int i = 0; i < shownSkillState.Length; i++) shownSkillState[i] = -1;
    }

    /// <summary>F2 스킬 패널을 안 열어도 스킬 바에서 바로 쿨타임을 확인할 수 있게 매 프레임 갱신.
    /// 배운 스킬이 생기거나 레벨·등급이 바뀌면 칸을 켜고 아이콘·Lv을 갱신한다.</summary>
    readonly int[] shownCooldownTenths = { -1, -1, -1, -1 };

    public void UpdateCooldowns()
    {
        if (skillBarRoot == null || !skillBarRoot.activeSelf) return;
        if (cachedGates == null && cooldownPlayer != null) cachedGates = cooldownPlayer.GetComponent<PlayerSkillUnlocks>();

        int visible = 0;
        for (int i = 0; i < SkillOrder.Length; i++)
        {
            SkillInfo(SkillOrder[i], out bool unlocked, out SkillTier tier, out int level);
            int state = unlocked ? (int)tier * 1000 + Mathf.Max(1, level) : 0;
            if (state != shownSkillState[i])
            {
                shownSkillState[i] = state;
                skillSlotRoots[i].SetActive(unlocked);
                if (unlocked) RefreshSkillSlot(i, tier, level);
            }
            if (!unlocked) continue;
            visible++;

            SlotView slot = skillSlots[i];
            SkillCooldown(SkillOrder[i], out float remaining, out float max);
            slot.cooldownFill.fillAmount = max > 0f ? Mathf.Clamp01(remaining / max) : 0f;

            // 0.05초 미만은 거의 다 된 것으로 보고 숫자를 감춰 깜빡임 방지.
            bool showNumber = remaining > 0.05f;
            if (slot.cooldownText.enabled != showNumber) slot.cooldownText.enabled = showNumber;
            if (showNumber)
            {
                // UI 최적화: 보이는 숫자(0.1초 단위)가 바뀔 때만 문자열을 만들어 대입
                int shown = remaining >= 9.95f ? Mathf.CeilToInt(remaining) * 10 : Mathf.RoundToInt(remaining * 10f);
                if (shownCooldownTenths[i] != shown)
                {
                    shownCooldownTenths[i] = shown;
                    slot.cooldownText.text = remaining >= 9.95f ? (shown / 10).ToString() : (shown / 10f).ToString("0.0");
                }
            }
            else shownCooldownTenths[i] = -1;
        }

        float w = visible <= 0 ? SlotSize : visible * SlotSize + (visible - 1) * SlotGap;
        if (!Mathf.Approximately(skillBarRect.sizeDelta.x, w))
            skillBarRect.sizeDelta = new Vector2(w, SlotSize + 8f);
    }

    void RefreshSkillSlot(int i, SkillTier tier, int level)
    {
        SlotView slot = skillSlots[i];
        slot.icon.sprite = InventoryOfferIcons.Get(WaveBonusOffer.Skill(SkillOrder[i], tier));
        slot.icon.enabled = true;
        Color c = SkillTierUtil.GetColor(tier);
        slot.tierAccent.color = new Color(c.r, c.g, c.b, 0.42f);
        slot.stackText.enabled = true;
        slot.stackText.text = $"Lv{Mathf.Max(1, level)}";
    }

    void SkillInfo(SkillOfferKind kind, out bool unlocked, out SkillTier tier, out int level)
    {
        unlocked = false; tier = SkillTier.Common; level = 0;
        if (cachedGates == null) return;
        switch (kind)
        {
            case SkillOfferKind.CrossSlash: unlocked = cachedGates.crossSlashUnlocked; tier = cachedGates.crossSlashTier; level = cachedGates.crossSlashSkillLevel; break;
            case SkillOfferKind.BladeBolt: unlocked = cachedGates.bladeBoltUnlocked; tier = cachedGates.bladeBoltTier; level = cachedGates.bladeBoltSkillLevel; break;
            case SkillOfferKind.SlashDash: unlocked = cachedGates.slashDashUnlocked; tier = cachedGates.slashDashTier; level = cachedGates.slashDashSkillLevel; break;
            case SkillOfferKind.BladeStorm: unlocked = cachedGates.bladeStormUnlocked; tier = SkillTier.Legendary; level = cachedGates.bladeStormSkillLevel; break;
        }
    }

    /// <summary>스킬 종류별 남은 쿨타임·최대 쿨타임(초). 미해금/미장착이면 둘 다 0.</summary>
    void SkillCooldown(SkillOfferKind kind, out float remaining, out float max)
    {
        remaining = 0f;
        max = 0f;
        switch (kind)
        {
            case SkillOfferKind.CrossSlash:
                if (cachedCrossSlash == null) return;
                remaining = cachedCrossSlash.CooldownRemaining;
                max = cachedCrossSlash.cooldown;
                return;
            case SkillOfferKind.BladeBolt:
                if (cachedBladeBolt == null) return;
                remaining = cachedBladeBolt.CooldownRemaining;
                max = cachedBladeBolt.cooldown;
                return;
            case SkillOfferKind.SlashDash:
                if (cachedSlashDash == null) return;
                remaining = cachedSlashDash.CooldownRemaining;
                max = cachedSlashDash.cooldown;
                return;
            case SkillOfferKind.BladeStorm:
                if (cachedBladeStorm == null) return;
                remaining = cachedBladeStorm.StormCooldownRemaining;
                max = cachedBladeStorm.stormCooldown;
                return;
        }
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite WhiteSprite()
    {
        if (s_whiteSprite != null) return s_whiteSprite;
        Texture2D tex = Texture2D.whiteTexture;
        s_whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return s_whiteSprite;
    }
}
