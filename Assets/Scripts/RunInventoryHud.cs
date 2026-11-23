using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>우상단 5칸 인벤토리 바. 웨이브 보상이 <see cref="RunInventoryState"/>에 들어가면 아이콘 표시.</summary>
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
    SlotView[] slots = new SlotView[RunInventoryState.SlotCount];
    Sprite emptyFrameSprite;
    static Sprite s_whiteSprite;

    // F2 안 눌러도 쿨타임이 보이도록(사용자 요청, 2026-09-30) — 인벤 슬롯 위에 원형 쿨타임 오버레이.
    PlayerController cooldownPlayer;
    PlayerCrossSlashSkill cachedCrossSlash;
    PlayerBladeBoltSkill cachedBladeBolt;
    PlayerSlashDashSkill cachedSlashDash;
    PlayerDualSkillsGH cachedBladeStorm;

    public void Rebuild(Transform hudRoot, TMP_FontAsset font)
    {
        if (barRoot != null)
            Destroy(barRoot);

        emptyFrameSprite = InventoryOfferIcons.GetEmptySlotFrame();

        barRoot = new GameObject("InventoryBar", typeof(RectTransform));
        barRoot.transform.SetParent(hudRoot, false);

        RectTransform barRt = barRoot.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(1f, 1f);
        barRt.anchorMax = new Vector2(1f, 1f);
        barRt.pivot = new Vector2(1f, 1f);
        float totalW = RunInventoryState.SlotCount * SlotSize + (RunInventoryState.SlotCount - 1) * SlotGap;
        barRt.sizeDelta = new Vector2(totalW, SlotSize + 8f);
        barRt.anchoredPosition = new Vector2(-RightInset, -TopInset);

        var hlg = barRoot.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = SlotGap;
        hlg.childAlignment = TextAnchor.UpperRight;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.padding = new RectOffset(0, 0, 4, 0);

        for (int i = 0; i < RunInventoryState.SlotCount; i++)
            slots[i] = CreateSlot(barRoot.transform, i, font);

        RefreshAllSlots();
    }

    SlotView CreateSlot(Transform parent, int index, TMP_FontAsset font)
    {
        var root = new GameObject($"InvSlot_{index + 1}", typeof(RectTransform));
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
        numText.text = (index + 1).ToString();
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

        if (hide) return;

        for (int i = 0; i < RunInventoryState.SlotCount; i++)
            RefreshSlot(i);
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
    }

    /// <summary>F2 스킬 패널을 안 열어도 인벤 슬롯 위에서 바로 쿨타임을 확인할 수 있게 매 프레임 갱신.</summary>
    readonly int[] shownCooldownTenths = { -1, -1, -1, -1, -1, -1, -1, -1 };

    public void UpdateCooldowns()
    {
        if (slots == null || slots.Length == 0 || barRoot == null || !barRoot.activeSelf) return;

        for (int i = 0; i < RunInventoryState.SlotCount; i++)
        {
            SlotView slot = slots[i];
            if (slot.cooldownFill == null) continue;

            RunInventoryState.InventoryEntry entry = RunInventoryState.GetSlot(i);
            float remaining = 0f;
            float max = 0f;
            if (entry.occupied && entry.offer.isSkill)
                SkillCooldown(entry.offer.skill, out remaining, out max);

            float frac = max > 0f ? Mathf.Clamp01(remaining / max) : 0f;
            slot.cooldownFill.fillAmount = frac;

            if (slot.cooldownText != null)
            {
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
