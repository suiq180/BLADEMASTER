using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public Vector3 offset;
    public float minY = 0f;

    [Header("Shake")]
    // 2026-09-30: 사용자 피드백으로 기본 타격 셰이크를 살짝 줄임(0.18 → 0.12).
    public float defaultShakeIntensity = 0.12f;
    public float defaultShakeDuration  = 0.12f;

    public static CameraFollow Instance { get; private set; }

    private float shakeEndTime   = -1f;
    private float shakeDuration  = 0.12f;
    private float shakeIntensity = 0.18f;
    private Vector3 shakeOffset  = Vector3.zero;

    void Awake()
    {
        Instance = this;
    }

    public void Shake(float intensity = -1f, float duration = -1f)
    {
        shakeIntensity = intensity < 0f ? defaultShakeIntensity : intensity;
        shakeDuration  = duration  < 0f ? defaultShakeDuration  : duration;
        shakeEndTime   = Time.time + shakeDuration;
    }

    void LateUpdate()
    {
        if (player == null) return;

        if (Time.time < shakeEndTime)
        {
            float t = (shakeEndTime - Time.time) / shakeDuration;
            shakeOffset = (Vector3)(Random.insideUnitCircle * shakeIntensity * t);
        }
        else
        {
            shakeOffset = Vector3.zero;
        }

        Vector3 targetPosition = player.position + offset + shakeOffset;

        if (targetPosition.y < minY)
            targetPosition.y = minY;

        targetPosition.z = transform.position.z;
        transform.position = targetPosition;
    }
}
