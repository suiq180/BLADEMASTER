using System.Collections.Generic;

using UnityEngine;



/// <summary>8웨이브 고정 몹 구성 테이블(트랜스크립트 BuildFixedWaveSpawnList 기준).</summary>

public static class CampaignWaveComposition

{

    public static List<List<MonsterSpawner.SpawnInfo>> BuildFixedWaveSpawnLists()

    {

        GameObject sk = CampaignSpawnTemplates.Skeleton;

        GameObject eliteSk = CampaignSpawnTemplates.EliteSkeleton;

        GameObject eye = CampaignSpawnTemplates.FlyingEye;

        GameObject eliteEye = CampaignSpawnTemplates.EliteFlyingEye;

        GameObject gob = CampaignSpawnTemplates.Goblin;

        GameObject eliteGob = CampaignSpawnTemplates.EliteGoblin;

        GameObject crimsonGob = CampaignSpawnTemplates.CrimsonGoblin;



        if (sk == null)

            return new List<List<MonsterSpawner.SpawnInfo>>();



        var waves = new List<List<MonsterSpawner.SpawnInfo>>(8);



        waves.Add(Wave(Entry(sk, 10, 4, 0f, 1.05f)));



        waves.Add(Wave(

            Entry(sk, 7, 3, 0f, 1.05f),

            eliteSk != null ? Entry(eliteSk, 5, 2, 1.2f, 1.25f) : null));



        waves.Add(Wave(

            Entry(sk, 6, 3, 0f, 1.05f),

            eye != null ? Entry(eye, 5, 2, 2f, 2f) : null));



        waves.Add(Wave(

            eliteSk != null ? Entry(eliteSk, 5, 2, 0f, 1.15f) : Entry(sk, 5, 2, 0f, 1.15f),

            eye != null ? Entry(eye, 4, 2, 1.4f, 1.95f) : null,

            eliteEye != null ? Entry(eliteEye, 3, 2, 2.6f, 1.85f) : null));



        waves.Add(Wave(

            eye != null ? Entry(eye, 5, 2, 0f, 1.95f) : null,

            Entry(sk, 3, 2, 1f, 1.05f),

            Entry(sk, 3, 2, 1.8f, 1.05f),

            gob != null ? Entry(gob, 4, 2, 3.2f, 1.55f) : Entry(sk, 4, 2, 3.2f, 1.05f)));



        waves.Add(Wave(

            eye != null ? Entry(eye, 4, 2, 0f, 1.95f) : null,

            Entry(sk, 3, 2, 1f, 1.05f),

            Entry(sk, 3, 2, 1.8f, 1.05f),

            gob != null ? Entry(gob, 3, 2, 2.8f, 1.55f) : Entry(sk, 3, 2, 2.8f, 1.05f),

            eliteGob != null ? Entry(eliteGob, 3, 2, 3.8f, 1.45f) : null));



        waves.Add(Wave(

            eliteEye != null ? Entry(eliteEye, 4, 2, 0f, 1.75f) : (eye != null ? Entry(eye, 4, 2, 0f, 1.75f) : null),

            eliteGob != null ? Entry(eliteGob, 4, 2, 1.1f, 1.45f) : (gob != null ? Entry(gob, 4, 2, 1.1f, 1.55f) : null),

            Entry(sk, 3, 2, 2.2f, 1f),

            Entry(sk, 3, 2, 2.9f, 1f),

            Entry(sk, 3, 2, 3.6f, 1f)));



        waves.Add(Wave(

            crimsonGob != null ? Entry(crimsonGob, 2, 1, 0f, 1.35f) : (gob != null ? Entry(gob, 2, 2, 0f, 1.35f) : null),

            Entry(sk, 3, 2, 1.4f, 0.95f),

            Entry(sk, 3, 2, 2.1f, 0.95f),

            Entry(sk, 3, 2, 2.8f, 0.95f)));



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

