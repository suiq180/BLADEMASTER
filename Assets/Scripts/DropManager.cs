using UnityEngine;

public class DropManager : MonoBehaviour
{
    public static DropManager Instance { get; private set; }

    [Header("Drop Chances")]
    [Range(0f, 1f)] public float healthDropChance = 0.22f;
    [Range(0f, 1f)] public float staminaDropChance = 0.24f;
    public bool bossGuaranteedDrop = true;

    [Header("Drop Prefabs (Optional)")]
    public GameObject healthDropPrefab;
    public GameObject staminaDropPrefab;

    [Header("Fallback Values")]
    public int fallbackHealthAmount = 18;
    public float fallbackStaminaAmount = 22f;
    public float fallbackLifeTime = 8f;

    [Header("Spawn Offset")]
    public Vector2 randomOffsetX = new Vector2(-0.45f, 0.45f);
    public Vector2 randomOffsetY = new Vector2(0.05f, 0.35f);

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

    public static void TrySpawnAt(Vector3 worldPosition, bool isBoss = false)
    {
        DropManager mgr = Ensure();
        if (mgr == null) return;
        mgr.SpawnInternal(worldPosition, isBoss);
    }

    static DropManager Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("[DropManager]");
        return go.AddComponent<DropManager>();
    }

    void SpawnInternal(Vector3 worldPosition, bool isBoss)
    {
        bool shouldDropHealth = Random.value < healthDropChance;
        bool shouldDropStamina = Random.value < staminaDropChance;

        if (isBoss && bossGuaranteedDrop)
        {
            shouldDropHealth = true;
            shouldDropStamina = true;
        }

        if (!shouldDropHealth && !shouldDropStamina) return;

        if (shouldDropHealth)
            SpawnDrop(DropPickup.DropType.Health, worldPosition);

        if (shouldDropStamina)
            SpawnDrop(DropPickup.DropType.Stamina, worldPosition);
    }

    void SpawnDrop(DropPickup.DropType type, Vector3 origin)
    {
        Vector3 pos = new Vector3(
            origin.x + Random.Range(randomOffsetX.x, randomOffsetX.y),
            origin.y + Random.Range(randomOffsetY.x, randomOffsetY.y),
            0f);

        GameObject prefab = type == DropPickup.DropType.Health ? healthDropPrefab : staminaDropPrefab;
        GameObject go = prefab != null ? Instantiate(prefab, pos, Quaternion.identity) : CreateFallbackDrop(type, pos);
        if (go == null) return;

        DropPickup pickup = go.GetComponent<DropPickup>();
        if (pickup == null) pickup = go.AddComponent<DropPickup>();

        pickup.dropType = type;
        pickup.healthAmount = fallbackHealthAmount;
        pickup.staminaAmount = fallbackStaminaAmount;
        pickup.lifeTime = fallbackLifeTime;
    }

    GameObject CreateFallbackDrop(DropPickup.DropType type, Vector3 position)
    {
        GameObject go = new GameObject(type == DropPickup.DropType.Health ? "Drop_Health" : "Drop_Stamina");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CreateWhiteSprite();
        sr.sortingOrder = 350;
        sr.color = type == DropPickup.DropType.Health
            ? new Color(0.95f, 0.2f, 0.25f, 0.95f)
            : new Color(0.15f, 0.85f, 1f, 0.95f);
        go.transform.localScale = new Vector3(0.28f, 0.28f, 1f);

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;
        return go;
    }

    static Sprite CreateWhiteSprite()
    {
        Texture2D texture = Texture2D.whiteTexture;
        Rect rect = new Rect(0f, 0f, texture.width, texture.height);
        return Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f);
    }
}
