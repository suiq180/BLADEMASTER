using UnityEngine;
using System.Collections.Generic;

public class MonsterSpawner : MonoBehaviour
{
    public enum WaveFlavor
    {
        Standard,
        Swarm,
        Frenzy,
        Brutal
    }

    [System.Serializable]
    public class SpawnInfo
    {
        public GameObject monsterPrefab;
        public int maxCount = 7;          // ?? ???? ???????
        public int maxAliveCount = 3;     // ????? ??????? ?? ??? ??
        public float spawnDelay = 0f;     // ?? ?? ????? ???? ????????
        public float spawnInterval = 1f;  // ?? ?? ???????? ???????? (?? 1??)

        [HideInInspector] public int spawnedCount = 0;
        [HideInInspector] public float lastSpawnTime = -10f;
        [HideInInspector] public bool spawnStarted = false;
        [HideInInspector] public readonly List<GameObject> aliveMonsters = new List<GameObject>();
        [HideInInspector] public bool baseCaptured = false;
        [HideInInspector] public int baseMaxAliveCount = 0;
        [HideInInspector] public float baseSpawnInterval = 1f;
        [HideInInspector] public bool loggedMissingPrefab;
    }

    [Header("Monster Spawn Settings")]
    public List<SpawnInfo> spawnList = new List<SpawnInfo>();

    [Header("Spawn Position Settings")]
    public float fixedY = -3f;
    public float minX = -5f;
    public float maxX = 5f;

    [Header("Wave Difficulty Scale")]
    public bool useWaveScaling = true;
    public int aliveBonusPerWave = 1;
    public int aliveBonusEvery = 2;
    public float intervalScalePerWave = 0.08f;
    public float minSpawnInterval = 0.25f;

    [Header("Wave Flavor Runtime")]
    public WaveFlavor currentFlavor = WaveFlavor.Standard;
    [Range(0f, 0.5f)] public float eliteChance = 0f;
    public float runtimeMoveSpeedMultiplier = 1f;
    public float runtimeHealthMultiplier = 1f;
    public float runtimeDamageMultiplier = 1f;

    public string CurrentFlavorLabel => currentFlavor.ToString();

    public static string FlavorLabelKorean(WaveFlavor f) => f switch
    {
        WaveFlavor.Standard => "표준",
        WaveFlavor.Swarm => "무리",
        WaveFlavor.Frenzy => "광폭",
        WaveFlavor.Brutal => "가혹",
        _ => f.ToString()
    };

    public string CurrentFlavorLabelKo => FlavorLabelKorean(currentFlavor);

    void Update()
    {
        // 2026-10-14 버그수정: 스킬 테스트 샌드박스에서는 웨이브 자동 스폰을 완전히 꺼서
        // F6 디버그 패널 버튼으로만 몬스터가 하나씩 나오게 함(테스트 중 필드가 저절로 채워지는 것 방지).
        if (SkillTestSession.FreezeWaveProgression)
            return;

        float currentTime = Time.time;

        foreach (var spawnInfo in spawnList)
        {
            CleanupDead(spawnInfo);
            if (spawnInfo.spawnedCount >= spawnInfo.maxCount) continue;
            if (spawnInfo.aliveMonsters.Count >= Mathf.Max(1, spawnInfo.maxAliveCount)) continue;

            // ???? ?????? ?????? ???? ????
            if (!spawnInfo.spawnStarted)
            {
                if (currentTime >= spawnInfo.spawnDelay)
                {
                    spawnInfo.spawnStarted = true;
                    spawnInfo.lastSpawnTime = currentTime - spawnInfo.spawnInterval; // ??? ???? ????????? ????
                }
                else
                {
                    continue; // ???? ?????? ?? ????
                }
            }

            // ?????? ???? ???????????? spawnInterval ??? ???????? ????
            if (currentTime - spawnInfo.lastSpawnTime >= spawnInfo.spawnInterval)
            {
                SpawnMonster(spawnInfo);
                spawnInfo.lastSpawnTime = currentTime;
            }
        }
    }

    void SpawnMonster(SpawnInfo info)
    {
        if (info.monsterPrefab == null)
        {
            if (!info.loggedMissingPrefab)
            {
                info.loggedMissingPrefab = true;
                Debug.LogWarning("[MonsterSpawner] monsterPrefab is missing — spawn skipped. Check StageManager templates.");
            }
            return;
        }

        float randomX = Random.Range(minX, maxX);
        Vector3 spawnPos = new Vector3(randomX, fixedY, 0);

        GameObject spawned = Instantiate(info.monsterPrefab, spawnPos, Quaternion.identity);
        if (!spawned.activeSelf)
            spawned.SetActive(true);

        // 2026-09-30 버그수정: 템플릿(monsterPrefab)이 죽은 상태(콜라이더 꺼짐·Rigidbody Static·
        // Animator 꺼짐)로 남아있으면 Instantiate가 그 상태를 그대로 복제해, 스크립트상 isDead는
        // false라 정상적으로 걷고 공격하는데 시각적으로는 사망 포즈에 얼어붙은 채 콜라이더도 꺼진
        // "유령 몬스터"가 나온다(접촉 판정은 플레이어 쪽 콜라이더만 보므로 공격은 그대로 들어감).
        // 새로 스폰된 개체는 항상 정상 상태로 시작하도록 강제 리셋.
        if (spawned.TryGetComponent<Collider2D>(out var spawnedCol))
            spawnedCol.enabled = true;
        if (spawned.TryGetComponent<Rigidbody2D>(out var spawnedRb) && spawnedRb.bodyType != RigidbodyType2D.Dynamic)
            spawnedRb.bodyType = RigidbodyType2D.Dynamic;
        if (spawned.TryGetComponent<Animator>(out var spawnedAnim))
            spawnedAnim.enabled = true;

        ApplyRuntimeModifiers(spawned);
        AttachBossFootAlignIfNeeded(spawned, ResolvePlayfieldGroundY(fixedY));
        info.spawnedCount++;
        info.aliveMonsters.Add(spawned);
    }

    static void AttachBossFootAlignIfNeeded(GameObject spawned, float groundY)
    {
        if (spawned == null) return;
        if (spawned.GetComponent<BringerOfDeathBossAI>() == null &&
            spawned.GetComponent<BossAI>() == null)
            return;

        if (spawned.GetComponent<BringerOfDeathBossAI>() != null)
        {
            BringerOfDeathBossFactory.ApplyGroundPhysics(spawned);
            BringerOfDeathBossFactory.ApplyBodyCollider(spawned);
        }

        AlignBossFeetToGround(spawned, groundY);

        BossSpawnFootAlign align = spawned.GetComponent<BossSpawnFootAlign>();
        if (align == null)
            align = spawned.AddComponent<BossSpawnFootAlign>();
        align.groundY = groundY;
    }

    /// <summary>플레이어(또는 필드 적)와 동일한 지면 Y.</summary>
    public static float ResolvePlayfieldGroundY(float fallbackSpawnerY)
    {
        Transform player = GameRefs.GetPlayerTransform();
        if (player != null)
            return player.position.y;

        EnemyAI[] groundEnemies = Object.FindObjectsByType<EnemyAI>();
        for (int i = 0; i < groundEnemies.Length; i++)
        {
            EnemyAI ai = groundEnemies[i];
            if (ai != null && ai.isActiveAndEnabled)
                return ai.transform.position.y;
        }

        return fallbackSpawnerY;
    }

    /// <summary>대형 보스 발 위치를 플레이어 지면 Y에 맞춥니다.</summary>
    public static void AlignBossFeetToGround(GameObject instance, float groundY)
    {
        if (instance == null) return;
        BringerOfDeathBossAI bringer = instance.GetComponent<BringerOfDeathBossAI>();
        BossAI legacyBoss = instance.GetComponent<BossAI>();
        if (bringer == null && legacyBoss == null)
            return;

        groundY = ResolvePlayfieldGroundY(groundY);

        if (bringer != null)
        {
            if (instance.TryGetComponent<Animator>(out Animator anim) && anim.isInitialized)
            {
                EnemyDeathAnimUtil.TryPlayState(anim, "Idle");
                anim.Update(0f);
            }

            Vector3 pos = instance.transform.position;
            pos.y = groundY + bringer.spawnFootLift;
            instance.transform.position = pos;
        }
        else
        {
            if (instance.TryGetComponent<Animator>(out Animator anim) && anim.isInitialized)
                anim.Update(0f);

            Physics2D.SyncTransforms();

            float targetBottomY = groundY + 0.04f;
            float lowest = float.PositiveInfinity;
            SpriteRenderer sr = instance.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                lowest = sr.bounds.min.y;

            if (lowest >= float.PositiveInfinity)
            {
                Collider2D[] cols = instance.GetComponents<Collider2D>();
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null && cols[i].enabled)
                        lowest = Mathf.Min(lowest, cols[i].bounds.min.y);
                }
            }

            if (lowest < float.PositiveInfinity)
            {
                float dy = targetBottomY - lowest;
                if (Mathf.Abs(dy) > 0.001f)
                    instance.transform.position += new Vector3(0f, dy, 0f);
            }
        }

        Physics2D.SyncTransforms();

        if (instance.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb))
        {
            rb.position = instance.transform.position;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.Sleep();
        }
    }

    void CleanupDead(SpawnInfo info)
    {
        for (int i = info.aliveMonsters.Count - 1; i >= 0; i--)
        {
            GameObject tracked = info.aliveMonsters[i];
            if (tracked == null)
            {
                info.aliveMonsters.RemoveAt(i);
                continue;
            }

            // Most enemy death flows disable collider and keep corpse object in scene.
            // Treat collider-disabled instances as no longer alive for spawn-cap purposes.
            Collider2D col = tracked.GetComponent<Collider2D>();
            if (!tracked.activeInHierarchy || (col != null && !col.enabled))
            {
                info.aliveMonsters.RemoveAt(i);
                continue;
            }

            // Flying eye stays physically present after death to finish landing animation.
            // Remove it from alive count as soon as it is marked dead.
            EnemyFlyingEyeAI flyingEye = tracked.GetComponent<EnemyFlyingEyeAI>();
            if (flyingEye != null && !flyingEye.IsAliveForSpawner)
            {
                info.aliveMonsters.RemoveAt(i);
                // 2026-08-14 버그수정: continue 누락 시 바로 아래 bringer 체크가 같은 i에
                // 두 번째 RemoveAt을 시도할 수 있어(리스트가 이미 한 칸 줄어든 상태) 잘못된
                // 요소 제거·범위 밖 인덱스 위험이 있었음. 현재 적 타입 구성상 실제로 두 컴포넌트가
                // 동시에 붙는 경우는 없어 아직 터지진 않았지만, 안전하게 continue로 방지.
                continue;
            }

            BringerOfDeathBossAI bringer = tracked.GetComponent<BringerOfDeathBossAI>();
            if (bringer != null && !bringer.IsAliveForSpawner)
                info.aliveMonsters.RemoveAt(i);
        }
    }

    public void UntrackMonster(GameObject monster)
    {
        if (spawnList == null || monster == null) return;
        for (int i = 0; i < spawnList.Count; i++)
            spawnList[i].aliveMonsters.Remove(monster);
    }

    public void ResetSpawner()
    {
        foreach (var info in spawnList)
        {
            info.spawnedCount = 0;
            info.lastSpawnTime = -10f;
            info.spawnStarted = false;
            info.loggedMissingPrefab = false;
            info.aliveMonsters.Clear();
        }
    }

    public int GetTotalAliveCount()
    {
        if (spawnList == null) return 0;
        int total = 0;
        for (int i = 0; i < spawnList.Count; i++)
        {
            CleanupDead(spawnList[i]);
            total += spawnList[i].aliveMonsters.Count;
        }

        return total;
    }

    public int GetTotalMaxSpawnCount()
    {
        if (spawnList == null) return 0;
        int total = 0;
        for (int i = 0; i < spawnList.Count; i++)
            total += Mathf.Max(0, spawnList[i].maxCount);
        return total;
    }

    public int GetTotalSpawnedCount()
    {
        if (spawnList == null) return 0;
        int total = 0;
        for (int i = 0; i < spawnList.Count; i++)
            total += Mathf.Max(0, spawnList[i].spawnedCount);
        return total;
    }

    public bool IsSpawnBudgetExhausted()
    {
        if (spawnList == null || spawnList.Count == 0) return true;
        for (int i = 0; i < spawnList.Count; i++)
        {
            SpawnInfo info = spawnList[i];
            if (info.spawnedCount < info.maxCount)
                return false;
        }

        return true;
    }

    public void DestroyAllTrackedMonsters()
    {
        if (spawnList == null) return;
        for (int i = 0; i < spawnList.Count; i++)
        {
            SpawnInfo info = spawnList[i];
            for (int j = info.aliveMonsters.Count - 1; j >= 0; j--)
            {
                GameObject go = info.aliveMonsters[j];
                if (go != null)
                    Destroy(go);
            }

            info.aliveMonsters.Clear();
            info.spawnedCount = 0;
            info.spawnStarted = false;
            info.lastSpawnTime = -10f;
        }
    }

    public void ApplyWaveDifficulty(int waveIndex)
    {
        if (!useWaveScaling) return;
        if (spawnList == null || spawnList.Count == 0) return;

        int safeWave = Mathf.Max(0, waveIndex);
        for (int i = 0; i < spawnList.Count; i++)
        {
            SpawnInfo info = spawnList[i];
            if (!info.baseCaptured)
            {
                info.baseCaptured = true;
                info.baseMaxAliveCount = Mathf.Max(1, info.maxAliveCount);
                info.baseSpawnInterval = Mathf.Max(minSpawnInterval, info.spawnInterval);
            }

            int bonusSteps = aliveBonusEvery > 0 ? (safeWave / aliveBonusEvery) : 0;
            info.maxAliveCount = Mathf.Max(1, info.baseMaxAliveCount + (aliveBonusPerWave * bonusSteps));

            float scaledInterval = info.baseSpawnInterval * (1f - (intervalScalePerWave * safeWave));
            info.spawnInterval = Mathf.Max(minSpawnInterval, scaledInterval);
        }
    }

    public void ApplyWaveFlavor(int waveIndex)
    {
        int safeWave = Mathf.Max(0, waveIndex);
        if (safeWave <= 0)
            currentFlavor = WaveFlavor.Standard;
        else if (safeWave % 4 == 1)
            currentFlavor = WaveFlavor.Swarm;
        else if (safeWave % 4 == 2)
            currentFlavor = WaveFlavor.Frenzy;
        else
            currentFlavor = WaveFlavor.Brutal;

        runtimeMoveSpeedMultiplier = 1f;
        runtimeHealthMultiplier = 1f;
        runtimeDamageMultiplier = 1f;
        eliteChance = 0f;

        switch (currentFlavor)
        {
            case WaveFlavor.Swarm:
                runtimeHealthMultiplier = 0.92f;
                runtimeDamageMultiplier = 0.95f;
                eliteChance = 0.04f;
                ApplySpawnPaceMultiplier(0.85f, 1);
                break;
            case WaveFlavor.Frenzy:
                runtimeMoveSpeedMultiplier = 1.16f;
                runtimeDamageMultiplier = 1.06f;
                eliteChance = 0.08f;
                ApplySpawnPaceMultiplier(0.72f, 1);
                break;
            case WaveFlavor.Brutal:
                runtimeMoveSpeedMultiplier = 1.10f;
                runtimeHealthMultiplier = 1.20f;
                runtimeDamageMultiplier = 1.14f;
                eliteChance = 0.14f;
                ApplySpawnPaceMultiplier(0.82f, 0);
                break;
            default:
                ApplySpawnPaceMultiplier(1f, 0);
                break;
        }
    }

    void ApplySpawnPaceMultiplier(float intervalMul, int aliveBonus)
    {
        if (spawnList == null) return;
        for (int i = 0; i < spawnList.Count; i++)
        {
            SpawnInfo info = spawnList[i];
            int baseAlive = info.baseCaptured ? info.baseMaxAliveCount : info.maxAliveCount;
            float baseInterval = info.baseCaptured ? info.baseSpawnInterval : info.spawnInterval;

            info.maxAliveCount = Mathf.Max(1, baseAlive + aliveBonus);
            info.spawnInterval = Mathf.Max(minSpawnInterval, baseInterval * intervalMul);
        }
    }

    void ApplyRuntimeModifiers(GameObject spawned)
    {
        if (spawned == null) return;
        bool isElite = eliteChance > 0f && Random.value < eliteChance;
        float hpMul = runtimeHealthMultiplier * (isElite ? 1.35f : 1f);
        float dmgMul = runtimeDamageMultiplier * (isElite ? 1.22f : 1f);
        float moveMul = runtimeMoveSpeedMultiplier * (isElite ? 1.12f : 1f);

        if (spawned.TryGetComponent<EnemyAI>(out var enemy))
        {
            enemy.maxHealth = Mathf.Max(1, Mathf.RoundToInt(enemy.maxHealth * hpMul));
            enemy.attackDamage = Mathf.Max(1, Mathf.RoundToInt(enemy.attackDamage * dmgMul));
            enemy.moveSpeed = Mathf.Max(0.1f, enemy.moveSpeed * moveMul);
        }
        if (spawned.TryGetComponent<EnemyDashAI>(out var dashEnemy))
        {
            dashEnemy.maxHealth = Mathf.Max(1, Mathf.RoundToInt(dashEnemy.maxHealth * hpMul));
            dashEnemy.contactDamage = Mathf.Max(1, Mathf.RoundToInt(dashEnemy.contactDamage * dmgMul));
            dashEnemy.moveSpeed = Mathf.Max(0.1f, dashEnemy.moveSpeed * moveMul);
        }
        if (spawned.TryGetComponent<EnemyRangedAI>(out var rangedEnemy))
        {
            rangedEnemy.maxHealth = Mathf.Max(1, Mathf.RoundToInt(rangedEnemy.maxHealth * hpMul));
            rangedEnemy.projectileDamage = Mathf.Max(1, Mathf.RoundToInt(rangedEnemy.projectileDamage * dmgMul));
            rangedEnemy.moveSpeed = Mathf.Max(0.1f, rangedEnemy.moveSpeed * moveMul);
        }
        if (spawned.TryGetComponent<EnemyFlyingEyeAI>(out var flyingEnemy))
        {
            flyingEnemy.maxHealth = Mathf.Max(1, Mathf.RoundToInt(flyingEnemy.maxHealth * hpMul));
            flyingEnemy.projectileDamage = Mathf.Max(1, Mathf.RoundToInt(flyingEnemy.projectileDamage * dmgMul));
            flyingEnemy.moveSpeed = Mathf.Max(0.1f, flyingEnemy.moveSpeed * moveMul);
        }

        if (isElite)
        {
            if (spawned.GetComponent<EliteMarker>() == null) spawned.AddComponent<EliteMarker>();
            spawned.transform.localScale *= 1.1f;
            var sr = spawned.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.color = new Color(1f, 0.86f, 0.42f, 1f);
        }
    }
}
