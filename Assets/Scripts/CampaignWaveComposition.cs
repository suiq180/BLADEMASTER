using System.Collections.Generic;

using UnityEngine;



/// <summary>맵별 8웨이브 몹 구성 테이블 — 맵별 몬스터·보스 기획서(2026-11-11) §4.
/// 표 숫자는 기획서 그대로. 실제 스폰 마릿수 ×1.3·동시 최대 +1은 <see cref="ApplyBalanceSpawnRules"/>(전투밸런스 §7.2).
/// 아직 프리팹이 없는 몹(개구리 3종·버섯·독버섯)은 <see cref="StandInFor"/>에서 기존 몹으로 대신 채운다 —
/// 프리팹이 생기면 StandInFor·Resolve만 바꾸면 된다.</summary>
public static class CampaignWaveComposition
{
    public enum Kind
    {
        Skeleton, EliteSkeleton, FlyingEye, EliteFlyingEye, Goblin, EliteGoblin, Crimson,
        Mushroom, PoisonMushroom,
        FrogShield, EliteFrogShield, FrogSpear, EliteFrogSpear, FrogThrower, EliteFrogThrower,
    }

    /// <summary>표 한 칸: 몹 종류 × 마릿수.</summary>
    public struct Slot
    {
        public Kind kind; public int count;
        public Slot(Kind kind, int count) { this.kind = kind; this.count = count; }
    }

    static Slot S(Kind k, int n) => new Slot(k, n);

    /// <summary>맵 번호(0부터)별 웨이브 표. 맵 1 = 0. 범위를 벗어나면 맵 1 표.</summary>
    public static Slot[][] Table(int campaignIndex)
    {
        switch (campaignIndex)
        {
            case 1:   // 맵 2 · 어둠의 삼림 (늪 · 개구리 부족)
                return new[]
                {
                    new[] { S(Kind.FlyingEye, 4), S(Kind.Skeleton, 6) },
                    new[] { S(Kind.FrogShield, 4), S(Kind.FlyingEye, 6) },
                    new[] { S(Kind.Mushroom, 3), S(Kind.FrogShield, 4), S(Kind.FlyingEye, 4) },
                    new[] { S(Kind.FrogSpear, 4), S(Kind.FrogShield, 4), S(Kind.Mushroom, 3) },
                    new[] { S(Kind.FrogThrower, 3), S(Kind.FrogSpear, 4), S(Kind.FlyingEye, 5) },
                    new[] { S(Kind.EliteFlyingEye, 4), S(Kind.EliteFrogShield, 2), S(Kind.Mushroom, 4), S(Kind.FrogSpear, 4) },          // ★
                    new[] { S(Kind.FrogThrower, 4), S(Kind.FrogShield, 5), S(Kind.Mushroom, 4), S(Kind.Goblin, 3) },                    // 고블린 = 맵 3 예고
                    new[] { S(Kind.PoisonMushroom, 2), S(Kind.FrogSpear, 5), S(Kind.FrogThrower, 3), S(Kind.FlyingEye, 6) },
                };
            case 2:   // 맵 3 · 사신의 숲 (악마 · 약탈대)
                return new[]
                {
                    new[] { S(Kind.Goblin, 6), S(Kind.Skeleton, 5) },
                    new[] { S(Kind.Goblin, 6), S(Kind.FrogThrower, 3), S(Kind.FlyingEye, 3) },
                    new[] { S(Kind.Goblin, 5), S(Kind.Mushroom, 4), S(Kind.EliteGoblin, 2) },
                    new[] { S(Kind.EliteFrogSpear, 3), S(Kind.Goblin, 6), S(Kind.FrogThrower, 3) },
                    new[] { S(Kind.Crimson, 1), S(Kind.Goblin, 8), S(Kind.EliteFlyingEye, 3) },
                    new[] { S(Kind.EliteGoblin, 4), S(Kind.PoisonMushroom, 2), S(Kind.EliteFrogShield, 3), S(Kind.Goblin, 5) },        // ★
                    new[] { S(Kind.Goblin, 6), S(Kind.Mushroom, 4), S(Kind.FrogThrower, 3), S(Kind.FrogSpear, 3) },
                    new[] { S(Kind.Crimson, 2), S(Kind.EliteGoblin, 4), S(Kind.Goblin, 8), S(Kind.EliteFrogThrower, 2) },
                };
            default:  // 맵 1 · 무너진 성벽 (언데드)
                return new[]
                {
                    new[] { S(Kind.Skeleton, 10) },
                    new[] { S(Kind.Skeleton, 8), S(Kind.EliteSkeleton, 2) },
                    new[] { S(Kind.Skeleton, 10) },                                           // Swarm: 빠르게 몰려옴
                    new[] { S(Kind.Skeleton, 8), S(Kind.EliteSkeleton, 4) },
                    new[] { S(Kind.Skeleton, 9), S(Kind.FlyingEye, 3) },
                    new[] { S(Kind.Skeleton, 8), S(Kind.EliteSkeleton, 3), S(Kind.FlyingEye, 3) },
                    new[] { S(Kind.EliteSkeleton, 6), S(Kind.Skeleton, 8) },                   // ★
                    new[] { S(Kind.Skeleton, 12), S(Kind.EliteSkeleton, 3) },
                };
        }
    }

    /// <summary>표의 웨이브 중 "빠르게 몰려옴"(Swarm) 웨이브 — 스폰 간격을 줄이고 동시 최대를 늘림.</summary>
    static bool IsSwarm(int campaignIndex, int waveIndex) => campaignIndex == 0 && waveIndex == 2;

    /// <summary>표의 ★ 정예 웨이브(맵 1 W7, 맵 2·3 W6).</summary>
    static bool IsEliteWave(int campaignIndex, int waveIndex) => waveIndex == (campaignIndex == 0 ? 6 : 5);

    /// <summary>웨이브 시작 배너에 붙일 성향 문구(보완목록 ST-3). 없으면 null.</summary>
    public static string WaveTag(int campaignIndex, int waveIndex) =>
        IsEliteWave(campaignIndex, waveIndex) ? "정예 웨이브"
        : IsSwarm(campaignIndex, waveIndex) ? "떼거리 — 빠르게 몰려온다"
        : null;

    /// <summary>프리팹을 못 찾은 종류만 역할이 비슷한 기존 몹 종류로 바꿈(2026-11-23 개구리 3종 프리팹 추가 —
    /// Resources/Enemies/Frog*.prefab이 빠졌을 때만 대체가 동작).</summary>
    public static Kind StandInFor(Kind k) => k switch
    {
        Kind.FrogShield or Kind.EliteFrogShield when CampaignSpawnTemplates.FrogGrunt == null => k == Kind.FrogShield ? Kind.Skeleton : Kind.EliteSkeleton,
        Kind.FrogSpear or Kind.EliteFrogSpear when CampaignSpawnTemplates.FrogGuardian == null => k == Kind.FrogSpear ? Kind.Skeleton : Kind.EliteSkeleton,
        Kind.FrogThrower or Kind.EliteFrogThrower when CampaignSpawnTemplates.FrogPotion == null => k == Kind.FrogThrower ? Kind.FlyingEye : Kind.EliteFlyingEye,
        _ => k,
    };

    /// <summary>몹 종류 → 스폰 템플릿. 정예 템플릿은 접근할 때마다 새 복제본을 만들므로 한 번 만든 표 안에서는 cache로 재사용.</summary>
    static GameObject Resolve(Kind k, Dictionary<Kind, GameObject> cache)
    {
        k = StandInFor(k);
        if (cache.TryGetValue(k, out var g)) return g;
        g = k switch
        {
            Kind.EliteSkeleton => CampaignSpawnTemplates.EliteSkeleton,
            Kind.FlyingEye => CampaignSpawnTemplates.FlyingEye,
            Kind.EliteFlyingEye => CampaignSpawnTemplates.EliteFlyingEye,
            Kind.Goblin => CampaignSpawnTemplates.Goblin,
            Kind.EliteGoblin => CampaignSpawnTemplates.EliteGoblin,
            Kind.Crimson => CampaignSpawnTemplates.CrimsonGoblin,
            Kind.Mushroom => CampaignSpawnTemplates.Mushroom,
            Kind.PoisonMushroom => CampaignSpawnTemplates.PoisonMushroom,
            Kind.FrogShield => CampaignSpawnTemplates.FrogGrunt,
            Kind.EliteFrogShield => CampaignSpawnTemplates.EliteFrogGrunt,
            Kind.FrogSpear => CampaignSpawnTemplates.FrogGuardian,
            Kind.EliteFrogSpear => CampaignSpawnTemplates.EliteFrogGuardian,
            Kind.FrogThrower => CampaignSpawnTemplates.FrogPotion,
            Kind.EliteFrogThrower => CampaignSpawnTemplates.EliteFrogPotion,
            _ => CampaignSpawnTemplates.Skeleton,
        };
        cache[k] = g;
        return g;
    }

    /// <summary>프리팹이 없어 다른 몹으로 대신 나오는 종류인지(스킬 테스트·로그 확인용).</summary>
    public static bool IsStandIn(Kind k) => StandInFor(k) != k;

    static float IntervalFor(Kind k) => k switch
    {
        Kind.FlyingEye or Kind.FrogThrower => 1.95f,
        Kind.EliteFlyingEye or Kind.EliteFrogThrower => 1.8f,
        Kind.Goblin => 1.55f,
        Kind.EliteGoblin => 1.45f,
        Kind.Crimson => 1.35f,
        Kind.Skeleton or Kind.FrogShield or Kind.FrogSpear => 1.05f,
        _ => 1.25f,   // 정예 해골·버섯류
    };

    /// <summary>맵별 고정 웨이브 표 → 스포너 목록. 첫 칸이 주력(동시 3, 단일 구성이면 4), 나머지는 2.
    /// 나중 칸일수록 늦게 나오기 시작(0 → 1.2 → 2.2 → 3.2초). 기존 공용 표의 간격·동시 최대 범위(2~4)를 따름.</summary>
    public static List<List<MonsterSpawner.SpawnInfo>> BuildFixedWaveSpawnLists(int campaignIndex = 0)
    {
        if (CampaignSpawnTemplates.Skeleton == null)
            return new List<List<MonsterSpawner.SpawnInfo>>();

        Slot[][] table = Table(campaignIndex);
        var cache = new Dictionary<Kind, GameObject>();
        var waves = new List<List<MonsterSpawner.SpawnInfo>>(table.Length);
        for (int w = 0; w < table.Length; w++)
        {
            bool swarm = IsSwarm(campaignIndex, w);
            var entries = new MonsterSpawner.SpawnInfo[table[w].Length];
            for (int i = 0; i < table[w].Length; i++)
            {
                Slot slot = table[w][i];
                int alive = i == 0 ? (table[w].Length == 1 ? 4 : 3) : 2;
                float interval = IntervalFor(slot.kind);
                if (swarm) { alive += 1; interval *= 0.75f; }
                float delay = i == 0 ? 0f : 0.2f + 1.0f * i;
                entries[i] = Entry(Resolve(slot.kind, cache), slot.count, alive, delay, interval);
            }
            waves.Add(Wave(entries));
        }
        return waves;
    }

    static List<MonsterSpawner.SpawnInfo> Wave(params MonsterSpawner.SpawnInfo[] entries)

    {

        var list = new List<MonsterSpawner.SpawnInfo>();

        for (int i = 0; i < entries.Length; i++)

        {

            if (entries[i]?.monsterPrefab != null)

                list.Add(entries[i]);

        }



        if (list.Count == 0 && CampaignSpawnTemplates.Skeleton != null)

            list.Add(Entry(CampaignSpawnTemplates.Skeleton, 10, 4, 0f, 1.05f));



        return list;

    }



    static MonsterSpawner.SpawnInfo Entry(GameObject prefab, int maxCount, int maxAlive, float delay, float interval) =>

        new MonsterSpawner.SpawnInfo

        {

            monsterPrefab = prefab,

            maxCount = maxCount,

            maxAliveCount = Mathf.Clamp(maxAlive, 1, 6),

            spawnDelay = delay,

            spawnInterval = Mathf.Max(0.2f, interval)

        };



    /// 전투밸런스 기획서 §7.2: 표의 마릿수 × countMultiplier(반올림), concurrentBonusFromWave번째 웨이브부터
    /// 웨이브마다 동시 최대 +concurrentBonus(가장 많은 항목에, 상한 concurrentCap). 표는 기획서 숫자 그대로 두고 여기서 한 번만 곱한다.
    public static void ApplyBalanceSpawnRules(List<List<MonsterSpawner.SpawnInfo>> waves)
    {
        if (waves == null) return;
        var s = CombatBalanceConfig.Active.spawning;
        for (int w = 0; w < waves.Count; w++)
        {
            var list = waves[w];
            if (list == null) continue;
            MonsterSpawner.SpawnInfo main = null;
            foreach (var info in list)
            {
                info.maxCount = Mathf.Max(1, Mathf.RoundToInt(info.maxCount * s.countMultiplier));
                if (main == null || info.maxCount > main.maxCount) main = info;
            }
            // 동시 최대 +1은 웨이브 전체에 한 번(가장 많은 항목에) — 항목마다 더하면 W5~W7이 +4~5가 됨
            if (main != null && w + 1 >= s.concurrentBonusFromWave)
                main.maxAliveCount = Mathf.Min(Mathf.Max(1, s.concurrentCap), main.maxAliveCount + s.concurrentBonus);
        }
    }

    public static List<MonsterSpawner.SpawnInfo> CloneSpawnList(List<MonsterSpawner.SpawnInfo> source)

    {

        if (source == null)

            return new List<MonsterSpawner.SpawnInfo>();



        var clone = new List<MonsterSpawner.SpawnInfo>(source.Count);

        for (int i = 0; i < source.Count; i++)

        {

            MonsterSpawner.SpawnInfo s = source[i];

            clone.Add(new MonsterSpawner.SpawnInfo

            {

                monsterPrefab = s.monsterPrefab,

                maxCount = s.maxCount,

                maxAliveCount = s.maxAliveCount,

                spawnDelay = s.spawnDelay,

                spawnInterval = s.spawnInterval

            });

        }



        return clone;

    }



    public static int SumMaxCount(IList<MonsterSpawner.SpawnInfo> list)

    {

        if (list == null)

            return 0;

        int sum = 0;

        for (int i = 0; i < list.Count; i++)

            sum += Mathf.Max(0, list[i].maxCount);

        return Mathf.Max(1, sum);

    }

}

