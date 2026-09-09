using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>우상단 5칸 인벤토리 바. 웨이브 보상이 <see cref="RunInventoryState"/>에 들어가면 아이콘 표시.</summary>
[DisallowMultipleComponent]
public class RunInventoryHud : MonoBehaviour
{
    const float SlotSize = 54f;
    const float SlotGap = 6f;
    const float TopInset = 118f;
    const float RightInset = 14f;

    struct SlotView
    {
        public Image frame;
        public Image icon;
        public Image tierAccent;
    }

    GameObject barRoot;
    SlotView[] slots = new SlotView[RunInventoryState.SlotCount];
    Sprite emptyFrameSprite;
    static Sprite s_whiteSprite;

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

        var num = new GameObject("Index", typeof(RectTransform));
        num.transform.SetParent(root.transform, false);
        var numText = num.AddComponent<TextMeshProUGUI>();
        numText.font = font;
        numText.fontSize = 14f;
        numText.fontStyle = FontStyles.Bold;
        numText.alignment = TextAlignmentOptions.BottomRight;
        numText.color = new Color(0.65f, 0.75f, 0.88f, 0.9f);
        numText.text = (index + 1).ToString();
        numText.raycastTarget = false;
        RectTransform numRt = num.GetComponent<RectTransform>();
        numRt.anchorMin = new Vector2(1f, 0f);
        numRt.anchorMax = new Vector2(1f, 0f);
        numRt.pivot = new Vector2(1f, 0f);
        numRt.anchoredPosition = new Vector2(-4f, 3f);
        numRt.sizeDelta = new Vector2(18f, 16f);

        return new SlotView { frame = frameImg, icon = iconImg, tierAccent = accentImg };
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
            return;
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
