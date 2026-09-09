using System;
using UnityEngine;

/// <summary>인벤토리 5칸 보기(I) · 가득 찼을 때 웨이브 보상 교체 UI.</summary>
public class RunInventoryManager : MonoBehaviour
{
    public static RunInventoryManager Instance { get; private set; }

    [Tooltip("기본 배율. 해상도가 크면 자동으로 더 키웁니다.")]
    [Range(1.5f, 4f)] public float uiScale = 2.4f;

    bool viewOpen;
    bool swapMode;
    WaveBonusOffer pendingSwapOffer;
    Action onSwapComplete;
    PlayerController cachedPlayer;
    PlayerDualSkillsGH cachedBladeStorm;

    GUIStyle panelStyle;
    GUIStyle headerStyle;
    GUIStyle subStyle;
    GUIStyle slotStyle;
    GUIStyle slotButtonStyle;
    GUIStyle hintStyle;
    float stylesBuiltForScale = -1f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (swapMode) return;
        if (SkillTestSession.FreezeWaveProgression) return;

        if (Input.GetKeyDown(KeyCode.I))
            viewOpen = !viewOpen;
    }

    void OnGUI()
    {
        if (swapMode)
            DrawSwapPanel();
        else if (viewOpen)
            DrawViewPanel();
    }

    public static RunInventoryManager Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("[RunInventoryManager]");
        return go.AddComponent<RunInventoryManager>();
    }

    public void BeginSwapAfterWavePick(WaveBonusOffer offer, PlayerController player, PlayerDualSkillsGH bladeStorm,
        Action onCompleted)
    {
        pendingSwapOffer = offer;
        cachedPlayer = player;
        cachedBladeStorm = bladeStorm;
        onSwapComplete = onCompleted;
        swapMode = true;
        viewOpen = false;
        Time.timeScale = 0f;
    }

    float GetGuiScale()
    {
        float auto = Screen.height / 480f;
        return Mathf.Clamp(Mathf.Max(uiScale, auto), 1.8f, 3.5f);
    }

    void DrawDimOverlay(float scale)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width / scale, Screen.height / scale), Texture2D.whiteTexture);
        GUI.color = old;
    }

    void DrawViewPanel()
    {
        float s = GetGuiScale();
        EnsureGuiStyles(s);

        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        float sw = Screen.width / s;
        float sh = Screen.height / s;
        DrawDimOverlay(s);

        float w = Mathf.Min(760f, sw - 40f);
        float rowH = 56f;
        float h = 120f + rowH * RunInventoryState.SlotCount + 24f;
        float x = (sw - w) * 0.5f;
        float y = (sh - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), GUIContent.none, panelStyle);
        GUI.Label(new Rect(x + 20f, y + 16f, w - 40f, 40f), "인벤토리 (5칸)", headerStyle);
        GUI.Label(new Rect(x + 20f, y + 54f, w - 40f, 28f), "I 또는 Esc — 닫기", subStyle);

        float rowY = y + 92f;
        float rowW = w - 40f;
        float rowX = x + 20f;
        for (int i = 0; i < RunInventoryState.SlotCount; i++)
            DrawSlotRow(i, new Rect(rowX, rowY + i * (rowH + 8f), rowW, rowH), false);

        GUI.Label(new Rect(x + 20f, y + h - 36f, w - 40f, 28f),
            $"보유 {RunInventoryState.OccupiedCount} / {RunInventoryState.SlotCount}", hintStyle);

        GUI.matrix = old;

        if (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Escape))
            viewOpen = false;
    }

    void DrawSwapPanel()
    {
        float s = GetGuiScale();
        EnsureGuiStyles(s);

        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        float sw = Screen.width / s;
        float sh = Screen.height / s;
        DrawDimOverlay(s);

        float w = Mathf.Min(800f, sw - 32f);
        float rowH = 58f;
        float h = 200f + rowH * RunInventoryState.SlotCount + 20f;
        float x = (sw - w) * 0.5f;
        float y = (sh - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), GUIContent.none, panelStyle);
        GUI.Label(new Rect(x + 20f, y + 14f, w - 40f, 42f), "인벤토리가 가득 찼습니다", headerStyle);
        GUI.Label(new Rect(x + 20f, y + 52f, w - 40f, 30f), "교체할 칸 번호 1 ~ 5 를 누르세요", subStyle);
        GUI.Label(new Rect(x + 20f, y + 84f, w - 40f, 52f),
            "새 보상: " + WaveBonusManager.FormatOfferLabel(pendingSwapOffer), slotStyle);

        float rowY = y + 148f;
        float rowW = w - 40f;
        float rowX = x + 20f;
        for (int i = 0; i < RunInventoryState.SlotCount; i++)
            DrawSlotRow(i, new Rect(rowX, rowY + i * (rowH + 8f), rowW, rowH), true);

        GUI.matrix = old;

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) ConfirmSwap(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) ConfirmSwap(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) ConfirmSwap(2);
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) ConfirmSwap(3);
        if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) ConfirmSwap(4);
    }

    void DrawSlotRow(int index, Rect rect, bool swapHighlight)
    {
        RunInventoryState.InventoryEntry entry = RunInventoryState.GetSlot(index);
        string body = entry.occupied
            ? WaveBonusManager.FormatOfferLabel(entry.offer)
            : "(비어 있음)";
        string label = $"[{index + 1}]  {body}";
        if (swapHighlight)
            label += "  ← 이 칸으로 교체";

        GUIStyle style = swapHighlight ? slotButtonStyle : slotStyle;
        if (swapHighlight && GUI.Button(rect, label, slotButtonStyle))
            ConfirmSwap(index);
        else
            GUI.Label(rect, label, style);
    }

    void ConfirmSwap(int slotIndex)
    {
        if (!swapMode) return;

        WaveBonusManager bonus = WaveBonusManager.Ensure();
        RunInventoryState.ReplaceAt(slotIndex, pendingSwapOffer, out WaveBonusOffer previous, out bool hadPrevious);
        if (hadPrevious)
            bonus.RevokeOffer(previous, cachedPlayer);

        bonus.ApplyOffer(pendingSwapOffer, cachedPlayer, cachedBladeStorm);

        swapMode = false;
        pendingSwapOffer = default;
        Time.timeScale = 1f;
        Action done = onSwapComplete;
        onSwapComplete = null;
        done?.Invoke();
    }

    void EnsureGuiStyles(float scale)
    {
        if (panelStyle != null && Mathf.Abs(stylesBuiltForScale - scale) < 0.05f)
            return;

        stylesBuiltForScale = scale;
        int header = Mathf.RoundToInt(34f * (scale / 2.4f));
        int sub = Mathf.RoundToInt(22f * (scale / 2.4f));
        int slot = Mathf.RoundToInt(20f * (scale / 2.4f));
        int btn = Mathf.RoundToInt(21f * (scale / 2.4f));

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = MakeTex(new Color(0.06f, 0.09f, 0.14f, 0.98f));

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = header,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft
        };
        headerStyle.normal.textColor = new Color(0.45f, 1f, 1f);

        subStyle = new GUIStyle(GUI.skin.label) { fontSize = sub };
        subStyle.normal.textColor = new Color(0.82f, 0.9f, 1f);

        slotStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = slot,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(12, 8, 8, 8)
        };
        slotStyle.normal.textColor = Color.white;
        slotStyle.normal.background = MakeTex(new Color(0.12f, 0.16f, 0.22f, 0.95f));

        slotButtonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = btn,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 10, 10, 10)
        };
        slotButtonStyle.normal.textColor = Color.white;

        hintStyle = new GUIStyle(GUI.skin.label) { fontSize = sub };
        hintStyle.normal.textColor = new Color(0.7f, 0.78f, 0.88f);
    }

    static Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }
}
