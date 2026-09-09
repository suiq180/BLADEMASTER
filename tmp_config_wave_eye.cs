using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConfigureWavesAndFlyingEye
{
    static T Ensure<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static Sprite FirstSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);
        if (!scene.IsValid()) throw new Exception("GameScene open failed");

        var stageManager = UnityEngine.Object.FindFirstObjectByType<StageManager>();
        if (stageManager == null) throw new Exception("StageManager not found");

        var sp1 = GameObject.Find("Spawner1")?.GetComponent<MonsterSpawner>();
        var sp2 = GameObject.Find("Spawner2")?.GetComponent<MonsterSpawner>();
        var sp3 = GameObject.Find("Spawner3")?.GetComponent<MonsterSpawner>();
        var sp4 = GameObject.Find("Spawner4")?.GetComponent<MonsterSpawner>();
        var sp5 = GameObject.Find("Spawner5")?.GetComponent<MonsterSpawner>();
        var sp6 = GameObject.Find("Spawner6")?.GetComponent<MonsterSpawner>();
        if (sp1 == null || sp2 == null || sp3 == null || sp4 == null || sp5 == null || sp6 == null)
            throw new Exception("One or more spawners missing");

        var skeleton = GameObject.Find("Skeleton");
        if (skeleton == null) throw new Exception("Skeleton template not found");

        var flyingEye = GameObject.Find("FlyingEye");
        if (flyingEye == null)
        {
            flyingEye = new GameObject("FlyingEye");
            flyingEye.layer = LayerMask.NameToLayer("Enemy");
            flyingEye.tag = "Enemy";

            var tr = flyingEye.transform;
            tr.position = new Vector3(-35f, 38f, 0f);
            tr.localScale = new Vector3(3.8f, 3.8f, 1f);

            var sr = Ensure<SpriteRenderer>(flyingEye);
            var sprite = FirstSprite("Assets/Monsters Creatures Fantasy/Sprites/Flying eye/Flight.png");
            if (sprite != null) sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingOrder = 10;

            var rb = Ensure<Rigidbody2D>(flyingEye);
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = Ensure<CircleCollider2D>(flyingEye);
            col.radius = 0.15f;

            var animator = Ensure<Animator>(flyingEye);
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Monsters Creatures Fantasy/Animations/Flying eye/Flight_0.controller");
            if (ctrl != null) animator.runtimeAnimatorController = ctrl;

            var attackPoint = new GameObject("ShotPoint");
            attackPoint.transform.SetParent(flyingEye.transform, false);
            attackPoint.transform.localPosition = new Vector3(0.15f, 0.02f, 0f);
        }

        var eyeAi = Ensure<EnemyFlyingEyeAI>(flyingEye);
        var shotPointTr = flyingEye.transform.Find("ShotPoint");
        if (shotPointTr != null) eyeAi.shotPoint = shotPointTr;
        eyeAi.maxHealth = 40;
        eyeAi.projectileDamage = 8;
        eyeAi.attackCooldown = 1.5f;
        eyeAi.preferredRange = 6f;
        eyeAi.detectRange = 11f;

        // Create projectile effect prefab if missing.
        const string fxPath = "Assets/effect/FlyingEyeProjectile.prefab";
        var projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fxPath);
        if (projectilePrefab == null)
        {
            var fx = new GameObject("FlyingEyeProjectile");
            var sr = Ensure<SpriteRenderer>(fx);
            sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            sr.color = new Color(0.75f, 0.95f, 1f, 0.95f);
            sr.sortingOrder = 220;
            fx.transform.localScale = new Vector3(0.12f, 0.12f, 1f);

            var col = Ensure<CircleCollider2D>(fx);
            col.isTrigger = true;
            col.radius = 0.45f;

            var projectile = Ensure<EnemyProjectile>(fx);
            projectile.lifeTime = 2.4f;
            projectile.speed = 10f;

            projectilePrefab = PrefabUtility.SaveAsPrefabAsset(fx, fxPath);
            UnityEngine.Object.DestroyImmediate(fx);
        }
        eyeAi.projectileEffectPrefab = projectilePrefab;

        void ConfigureSpawner(MonsterSpawner sp, int skeletonCount, int eyeCount, float skelInterval, float eyeDelay)
        {
            sp.useWaveScaling = false;
            sp.spawnList.Clear();

            var sk = new MonsterSpawner.SpawnInfo
            {
                monsterPrefab = skeleton,
                maxCount = skeletonCount,
                maxAliveCount = Mathf.Clamp(skeletonCount, 2, 5),
                spawnDelay = 0f,
                spawnInterval = skelInterval
            };
            sp.spawnList.Add(sk);

            if (eyeCount > 0)
            {
                var eye = new MonsterSpawner.SpawnInfo
                {
                    monsterPrefab = flyingEye,
                    maxCount = eyeCount,
                    maxAliveCount = Mathf.Clamp(eyeCount, 1, 3),
                    spawnDelay = eyeDelay,
                    spawnInterval = 2.6f
                };
                sp.spawnList.Add(eye);
            }
        }

        ConfigureSpawner(sp1, 3, 0, 1.35f, 0f);
        ConfigureSpawner(sp2, 5, 0, 1.15f, 0f);
        ConfigureSpawner(sp3, 7, 0, 1.0f, 0f);
        ConfigureSpawner(sp4, 7, 2, 0.95f, 3.5f);
        ConfigureSpawner(sp5, 8, 3, 0.9f, 3.0f);
        ConfigureSpawner(sp6, 9, 4, 0.85f, 2.4f);

        var stages = stageManager.stages;
        if (stages != null && stages.Length >= 6)
        {
            stages[0].stageName = "Wave 1";
            stages[0].requiredKills = 3;
            stages[1].stageName = "Wave 2";
            stages[1].requiredKills = 5;
            stages[2].stageName = "Wave 3";
            stages[2].requiredKills = 7;
            stages[3].stageName = "Wave 4";
            stages[3].requiredKills = 9;
            stages[4].stageName = "Wave 5";
            stages[4].requiredKills = 11;
            stages[5].stageName = "Wave 6";
            stages[5].requiredKills = 13;
        }

        stageManager.autoAdvanceWave = true;
        stageManager.firstWaveStartDelay = 0.5f;
        stageManager.nextWaveStartDelay = 1.2f;

        EditorUtility.SetDirty(stageManager);
        EditorUtility.SetDirty(sp1); EditorUtility.SetDirty(sp2); EditorUtility.SetDirty(sp3);
        EditorUtility.SetDirty(sp4); EditorUtility.SetDirty(sp5); EditorUtility.SetDirty(sp6);
        EditorUtility.SetDirty(flyingEye);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[WaveSetup] Configured waves + FlyingEye ranged setup successfully.");
    }
}
