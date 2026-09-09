using UnityEngine;

/// <summary>
/// Play Mode 전용 검기 미리보기. 실제 <see cref="BladeBoltProjectile"/>와 동일한 VFX 코드를 타게 하되
/// 타격은 하지 않습니다. 인스펙터 값을 고치며 Play 버튼 눌러 반복 확인할 수 있습니다.
/// </summary>
[DisallowMultipleComponent]
public class BladeBoltVfxPreview : MonoBehaviour
{
    [Header("Replay")]
    [Tooltip("플레이 중 수동 재생")]
    public KeyCode spawnKey = KeyCode.Space;
    public bool autoRepeat = true;
    [Min(0.25f)] public float repeatInterval = 2.4f;
    [Min(0f)] public float firstSpawnDelay = 0.35f;

    [Header("Bolt motion")]
    [Tooltip("이 미리보기 오브젝트 위치 기준 월드 오프셋")]
    public Vector3 spawnOffset = Vector3.zero;
    public Vector2 flyDirection = Vector2.right;
    public float boltSpeed = 14f;
    public float boltLifetime = 2.3f;

    [Header("VFX — matches PlayerBladeBoltSkill defaults")]
    public float trailInterval = 0.068f;
    public float trailVisualScale = 4.35f;
    public bool useTravelingSlashSprite = true;
    public bool emitArcStampTrail = false;
    public float travelingSlashScale = 1.78f;
    public Color travelingSlashTint = new Color(0.78f, 0.95f, 1f, 1f);
    public bool useEnergyParticles = false;
    public int visualSortingOrder = 112;
    [Tooltip("직진 검기용 스프라이트. 비우면 Resources `BM_Vfx/BoltTravelSlash` 시도.")]
    public Sprite crescentSlashSprite;
    public GameObject trailStampPrefab;
    public GameObject dissipateVfxPrefab;

    [Header("Energy layer (BoltEnergyParticles on)")]
    public float emissionPerSecond = 44f;
    public float driftBackSpeed = 3.2f;
    public float particleLife = 0.16f;
    public int startBurstCount = 14;

    [Header("Hud (Play Mode)")]
    public bool showHud = true;

    static GUIStyle hudLabelStyle;

    float nextSpawn;

    void Start()
    {
        nextSpawn = Time.time + firstSpawnDelay;
    }

    void Update()
    {
        if (!Application.isPlaying)
            return;

        if (Input.GetKeyDown(spawnKey))
            SpawnOne();

        if (autoRepeat && Time.time >= nextSpawn)
        {
            nextSpawn = Time.time + Mathf.Max(0.25f, repeatInterval);
            SpawnOne();
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying || !showHud)
            return;

        const int w = 440;
        GUI.Box(new Rect(8, 8, w, 68), GUIContent.none);
        GUILayout.BeginArea(new Rect(16, 12, w - 16, 64));
        if (hudLabelStyle == null)
            hudLabelStyle = new GUIStyle(GUI.skin.label) { richText = true };
        GUILayout.Label("<b>[BladeBolt VFX Preview]</b>  스페이스 = 한 번 더 | 자동 간격 인스펙터 조절", hudLabelStyle);
        GUILayout.Label($"자동 재생: {(autoRepeat ? "ON" : "OFF")}  |  간격 {repeatInterval:0.0}s  |  [{spawnKey}]");
        GUILayout.EndArea();
    }

    /// <summary>런타임 또는 컨텍스트 메뉴에서 호출.</summary>
    [ContextMenu("Spawn one bolt (needs Play Mode)")]
    public void SpawnOne()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[BladeBoltVfxPreview] 플레이 모드에서만 발사합니다.");
            return;
        }

        Vector2 dir = flyDirection.sqrMagnitude > 1e-4f ? flyDirection.normalized : Vector2.right;
        GameObject go = new GameObject("BladeBolt_PREVIEW");

        go.transform.position = transform.position + spawnOffset;

        if (useEnergyParticles)
        {
            var energy = go.AddComponent<BladeBoltEnergyVfx>();
            energy.emissionPerSecond = emissionPerSecond;
            energy.driftBackSpeed = driftBackSpeed;
            energy.particleLife = particleLife;
            energy.startBurstCount = startBurstCount;
        }

        var bolt = go.AddComponent<BladeBoltProjectile>();
        bolt.TrailStampPrefab = trailStampPrefab;
        bolt.DissipateVfxPrefab = dissipateVfxPrefab;
        bolt.TrailInterval = trailInterval;
        bolt.TrailVisualScale = trailVisualScale;
        bolt.UseEnergyVfx = useEnergyParticles;
        bolt.UseTravelingSlashSprite = useTravelingSlashSprite;
        bolt.EmitArcStampTrail = emitArcStampTrail;
        bolt.TravelingSpriteScale = travelingSlashScale;
        bolt.TravelingSpriteTint = travelingSlashTint;
        bolt.SkipHitDetection = true;

        LayerMask unusedMask = default;
        bool prevSuppress = SkillFxTuning.SuppressAllSkillVfx;
        SkillFxTuning.SuppressAllSkillVfx = false;
        try
        {
            bolt.Launch(dir, unusedMask, boltSpeed, boltLifetime, 0.2f, 1, visualSortingOrder, crescentSlashSprite);
        }
        finally
        {
            SkillFxTuning.SuppressAllSkillVfx = prevSuppress;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Copy tuning from PlayerBladeBoltSkill in scene")]
    void EditorCopyFromPlayerSkill()
    {
        var skill = FindAnyObjectByType<PlayerBladeBoltSkill>();
        if (skill == null)
        {
            Debug.LogWarning("[BladeBoltVfxPreview] 씬에 PlayerBladeBoltSkill 이 없습니다.");
            return;
        }

        trailInterval = skill.trailInterval;
        trailVisualScale = skill.trailSlashScale;
        useTravelingSlashSprite = skill.boltUseTravelingSlashSprite;
        emitArcStampTrail = skill.boltEmitArcStampTrail;
        travelingSlashScale = skill.boltTravelingSlashScale;
        travelingSlashTint = skill.boltTravelingSlashTint;
        useEnergyParticles = skill.boltEnergyParticles;
        crescentSlashSprite = skill.crescentSlashSprite;
        trailStampPrefab = skill.boltTrailStampPrefab;
        dissipateVfxPrefab = skill.boltDissipateVfxPrefab;
        visualSortingOrder = skill.visualSortingOrder;
        emissionPerSecond = skill.boltEnergyEmission;
        driftBackSpeed = skill.boltEnergyDriftBack;
        particleLife = skill.boltEnergyParticleLife;
        startBurstCount = skill.boltEnergyStartBurst;
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log("[BladeBoltVfxPreview] PlayerBladeBoltSkill 값을 복사했습니다.");
    }
#endif
}
