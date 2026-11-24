using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public Vector3 offset;
    public float minY = 0f;

    [Header("가로 경계 (2026-11-24 플레이 피드백: 맵 바깥이 보여 어색함)")]
    [Tooltip("켜면 카메라가 양쪽 벽 안쪽만 비춤. 벽은 씬의 '외벽2'(왼쪽)·'외벽'(오른쪽), 없으면 'Ground' 콜라이더 끝")]
    public bool clampToArena = true;
    float arenaMinX, arenaMaxX;
    bool arenaResolved;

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

        if (clampToArena) ClampToArena(ref targetPosition);

        targetPosition.z = transform.position.z;
        transform.position = targetPosition;
    }

    void ClampToArena(ref Vector3 p)
    {
        if (!arenaResolved) ResolveArena();
        if (arenaMaxX <= arenaMinX) return;
        var cam = GetComponent<Camera>();
        if (cam == null || !cam.orthographic) return;
        float half = cam.orthographicSize * cam.aspect;
        float lo = arenaMinX + half, hi = arenaMaxX - half;
        // 흔들림은 경계에서도 보이게(흔들림 오프셋은 자른 뒤 다시 더함)
        p.x = lo > hi ? (arenaMinX + arenaMaxX) * 0.5f + shakeOffset.x : Mathf.Clamp(p.x - shakeOffset.x, lo, hi) + shakeOffset.x;
    }

    void ResolveArena()
    {
        arenaResolved = true;
        var left = GameObject.Find("외벽2");
        var right = GameObject.Find("외벽");
        Collider2D lc = left != null ? left.GetComponent<Collider2D>() : null;
        Collider2D rc = right != null ? right.GetComponent<Collider2D>() : null;
        if (lc != null && rc != null)
        {
            arenaMinX = Mathf.Min(lc.bounds.max.x, rc.bounds.min.x);
            arenaMaxX = Mathf.Max(lc.bounds.max.x, rc.bounds.min.x);
            return;
        }
        var ground = GameObject.Find("Ground");
        Collider2D gc = ground != null ? ground.GetComponent<Collider2D>() : null;
        if (gc != null) { arenaMinX = gc.bounds.min.x; arenaMaxX = gc.bounds.max.x; }
    }
}
