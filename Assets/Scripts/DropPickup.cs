using UnityEngine;

public class DropPickup : MonoBehaviour
{
    public enum DropType
    {
        Health,
        Stamina
    }

    [Header("Drop")]
    public DropType dropType = DropType.Health;
    public int healthAmount = 18;
    public float staminaAmount = 22f;
    public float lifeTime = 8f;

    void Start()
    {
        Destroy(gameObject, Mathf.Max(0.5f, lifeTime));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out var player)) return;

        if (dropType == DropType.Health)
            player.Heal(healthAmount);
        else
            player.RestoreStamina(staminaAmount);

        Destroy(gameObject);
    }
}
