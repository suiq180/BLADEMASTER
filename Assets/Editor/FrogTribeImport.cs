#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// 개구리 부족 3종 임포트(맵별 몬스터·보스 기획서 §2.3·§5·§8.1).
/// 원본: Foozle Critters Enemy Pack 2 (CC0). 프로젝트 밖 _다운로드에셋 폴더에서 필요한 시트만 복사한다.
/// 다시 실행해도 같은 경로를 덮어쓴다(클립·컨트롤러·프리팹 GUID 유지).
public static class FrogTribeImport
{
    const string Src = "../../_다운로드에셋/extracted/Foozle_2DC0025_Critters_EnemyPack2_Pixel_Art/Foozle_2DC0025_Critters_EnemyPack2_Pixel_Art/";
    const string Art = "Assets/Art/Enemies/FoozleCritters2/";
    const string Anim = "Assets/Resources/BM/Frogs/";
    const string Prefabs = "Assets/Resources/Enemies/";
    const float Fps = 10f;

    static string SrcAbs(string rel) => Path.GetFullPath(Path.Combine(Application.dataPath, Src, rel));

    [MenuItem("BLADEMASTER/에셋 임포트/개구리 부족 3종")]
    public static void ImportAll()
    {
        ImportGrunt();
        ImportGuardian();
        ImportPotionmaster();
        string lic = SrcAbs("../License.txt");
        if (!File.Exists(lic)) lic = SrcAbs("License.txt");
        if (File.Exists(lic)) File.Copy(lic, Art + "License.txt", true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FrogTribeImport] 개구리 3종 임포트 완료");
    }

    // ───────── 방패병 (Grunt, 64px) ─────────
    static void ImportGrunt()
    {
        var pivot = new Vector2(36, 14);   // 몸통 중앙 · 발밑(OpaqueBounds 측정)
        Sprite[] S(string f) => BMSheetImporter.ImportSheet(SrcAbs("Grunt/Spritesheets/Grunt " + f + ".png"), Art + "Grunt/Grunt " + f + ".png", 64, 64, pivot);
        var idle = Clip("FrogGrunt_Idle", S("Idle"), true);
        var walk = Clip("FrogGrunt_Run", S("Run"), true);
        var atk = Clip("FrogGrunt_Attack", S("Attack"), false, (2, "AttackHit"), (8, "AttackEnd"));
        var hurt = Clip("FrogGrunt_Hurt", S("Hurt"), false);
        var death = Clip("FrogGrunt_Death", S("Death"), false);
        var block = Clip("FrogGrunt_ShieldBlock", S("Shield Block"), false);
        var ctrl = MeleeController("BM_FrogGrunt", idle, walk, atk, hurt, death, block);

        var go = MakeBody("FrogGrunt", idle, ctrl, scale: 3.2f, colSize: new Vector2(0.24f, 0.32f));
        var ai = go.AddComponent<EnemyAI>();
        ai.maxHealth = 70; ai.defense = 30; ai.attackDamage = 12; ai.moveSpeed = 0.9f;
        ai.attackRange = 1.0f; ai.attackCooldown = 2.4f; ai.xpReward = 12; ai.attackRadius = 0.7f;
        ai.attackPoint = AttackPoint(go, new Vector2(0.2f, 0.15f));
        go.AddComponent<FrogShieldBlock>();
        go.AddComponent<EnemyBalanceId>().id = "FrogGrunt";
        Save(go);
    }

    // ───────── 창병 (Guardian, 96px) ─────────
    static void ImportGuardian()
    {
        var pivot = new Vector2(50, 30);
        Sprite[] S(string f) => BMSheetImporter.ImportSheet(SrcAbs("Guardian/Spritesheet/Guardian " + f + ".png"), Art + "Guardian/Guardian " + f + ".png", 96, 96, pivot);
        var idle = Clip("FrogGuardian_Idle", S("Idle"), true);
        var walk = Clip("FrogGuardian_Walk", S("Walk"), true);
        var atk = Clip("FrogGuardian_Attack", S("Attack"), false, (3, "AttackHit"), (6, "AttackEnd"));
        var hurt = Clip("FrogGuardian_Hurt", S("Hurt"), false);
        var death = Clip("FrogGuardian_Death", S("Death"), false);
        var ctrl = MeleeController("BM_FrogGuardian", idle, walk, atk, hurt, death, null);

        var go = MakeBody("FrogGuardian", idle, ctrl, scale: 3.5f, colSize: new Vector2(0.26f, 0.26f));
        var ai = go.AddComponent<EnemyAI>();
        // 사거리 2.0 찌르기(해골의 2배). 창끝이 몸 앞 약 1.6까지 닿음 → 판정 원은 0.6~2.1 구간
        ai.maxHealth = 60; ai.defense = 15; ai.attackDamage = 15; ai.moveSpeed = 0.8f;
        ai.attackRange = 2.0f; ai.attackCooldown = 2.6f; ai.xpReward = 12; ai.attackRadius = 0.75f;
        ai.attackPoint = AttackPoint(go, new Vector2(0.38f, 0.12f));
        go.AddComponent<EnemyBalanceId>().id = "FrogGuardian";
        Save(go);
    }

    // ───────── 투척병 (Potionmaster, 96px) ─────────
    static void ImportPotionmaster()
    {
        var pivot = new Vector2(48, 30);
        Sprite[] S(string f) => BMSheetImporter.ImportSheet(SrcAbs("Potionmaster/Spritesheets/Potionmaster " + f + ".png"), Art + "Potionmaster/Potionmaster " + f + ".png", 96, 96, pivot);
        var idle = Clip("FrogPotion_Idle", S("Idle"), true);
        var walk = Clip("FrogPotion_Run", S("Run"), true);
        var thr = Clip("FrogPotion_Throw", S("Attack throw"), false);
        var tongue = Clip("FrogPotion_Tongue", S("Attack tongue"), false);
        var hurt = Clip("FrogPotion_Hurt", S("Hurt"), false);
        var death = Clip("FrogPotion_Death", S("Death"), false);

        var potions = new Sprite[4];
        for (int i = 0; i < 4; i++)
            potions[i] = BMSheetImporter.ImportSheet(SrcAbs("Projectiles/PNGs/Potion" + (i + 1) + ".png"), Art + "Projectiles/Potion" + (i + 1) + ".png", 32, 32, new Vector2(16, 16))[0];
        var pool = BMSheetImporter.ImportSheet(SrcAbs("Effects/PNGs/Poison Explosion.png"), Art + "Effects/Poison Explosion.png", 32, 32, new Vector2(16, 1));

        var ctrl = RangedController("BM_FrogPotion", idle, walk, thr, tongue, hurt, death);
        var go = MakeBody("FrogPotion", idle, ctrl, scale: 3.2f, colSize: new Vector2(0.2f, 0.32f));
        var ai = go.AddComponent<EnemyRangedAI>();
        ai.maxHealth = 40; ai.defense = 5; ai.projectileDamage = 10; ai.moveSpeed = 1.6f; ai.xpReward = 12;
        ai.detectRange = 9f; ai.preferredMinRange = 4f; ai.preferredMaxRange = 7f; ai.shotCooldown = 2.8f;
        ai.attackTriggerName = "isAttacking";
        ai.lobSprites = potions; ai.lobReleaseDelay = 0.4f; ai.lobFlightTime = 0.8f; ai.lobArcHeight = 2.2f; ai.lobSpriteScale = 3.2f;
        ai.poolFrames = pool; ai.poolDuration = 2f; ai.poolDpsPerDamage = 0.4f; ai.poolRadius = 0.8f; ai.poolScale = 3.2f;
        ai.tongueRange = 1.2f; ai.tongueDamageMul = 0.8f; ai.tongueCooldown = 1.6f; ai.tongueHitDelay = 0.3f; ai.tongueReach = 1.4f;
        ai.tongueTriggerName = "Tongue";
        ai.shotPoint = AttackPoint(go, new Vector2(0.08f, 0.3f), "ShotPoint");
        go.AddComponent<EnemyBalanceId>().id = "FrogPotion";
        Save(go);
    }

    // ───────── 공용 ─────────
    static AnimationClip Clip(string name, Sprite[] frames, bool loop, params (int, string)[] ev) =>
        BMSheetImporter.MakeClip(Anim + name + ".anim", frames, Fps, loop, ev);

    /// EnemyAI가 쓰는 파라미터(isWalking / isAttacking / isHurt / isDead) + 방패병은 isBlocking.
    static AnimatorController MeleeController(string name, AnimationClip idle, AnimationClip walk, AnimationClip atk,
        AnimationClip hurt, AnimationClip death, AnimationClip block)
    {
        var ac = NewController(name);
        ac.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        ac.AddParameter("isAttacking", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("isHurt", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("isDead", AnimatorControllerParameterType.Trigger);
        if (block != null) ac.AddParameter("isBlocking", AnimatorControllerParameterType.Bool);

        var sm = ac.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle; sm.defaultState = sIdle;
        var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
        var sAtk = sm.AddState("Attack"); sAtk.motion = atk;
        var sHurt = sm.AddState("Hurt"); sHurt.motion = hurt;
        var sDead = sm.AddState("Dead"); sDead.motion = death;

        Any(sm, sDead, "isDead");          // 사망이 가장 먼저
        Any(sm, sAtk, "isAttacking");
        Any(sm, sHurt, "isHurt");
        Bool(sIdle, sWalk, "isWalking", true);
        Bool(sWalk, sIdle, "isWalking", false);
        Exit(sAtk, sIdle); Exit(sHurt, sIdle);

        if (block != null)
        {
            var sBlock = sm.AddState("ShieldBlock"); sBlock.motion = block;
            Bool(sIdle, sBlock, "isBlocking", true);
            Bool(sWalk, sBlock, "isBlocking", true);
            Bool(sHurt, sBlock, "isBlocking", true);
            Bool(sBlock, sIdle, "isBlocking", false);
        }
        return ac;
    }

    /// EnemyRangedAI가 쓰는 파라미터(isWalking / isAttacking / Tongue / isHurt / Death).
    static AnimatorController RangedController(string name, AnimationClip idle, AnimationClip walk, AnimationClip thr,
        AnimationClip tongue, AnimationClip hurt, AnimationClip death)
    {
        var ac = NewController(name);
        ac.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        ac.AddParameter("isAttacking", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Tongue", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("isHurt", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle; sm.defaultState = sIdle;
        var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
        var sThr = sm.AddState("Attack1"); sThr.motion = thr;
        var sTon = sm.AddState("Tongue"); sTon.motion = tongue;
        var sHurt = sm.AddState("Hurt"); sHurt.motion = hurt;
        var sDead = sm.AddState("Death"); sDead.motion = death;

        Any(sm, sDead, "Death");
        Any(sm, sThr, "isAttacking");
        Any(sm, sTon, "Tongue");
        Any(sm, sHurt, "isHurt");
        Bool(sIdle, sWalk, "isWalking", true);
        Bool(sWalk, sIdle, "isWalking", false);
        Exit(sThr, sIdle); Exit(sTon, sIdle); Exit(sHurt, sIdle);
        return ac;
    }

    static AnimatorController NewController(string name)
    {
        string path = "Assets/Resources/BM/" + name + ".controller";
        // 다시 실행할 때는 상태·전환을 새로 만들기 위해 지우고 만든다(프리팹은 아래에서 다시 연결)
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    static void Any(AnimatorStateMachine sm, AnimatorState to, string trigger)
    {
        var t = sm.AddAnyStateTransition(to);
        t.AddCondition(AnimatorConditionMode.If, 0, trigger);
        t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
    }

    static void Bool(AnimatorState from, AnimatorState to, string param, bool value)
    {
        var t = from.AddTransition(to);
        t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, param);
        t.hasExitTime = false; t.duration = 0f;
    }

    static void Exit(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f;
    }

    static GameObject MakeBody(string name, AnimationClip idle, AnimatorController ctrl, float scale, Vector2 colSize)
    {
        var go = new GameObject(name);
        go.tag = "Enemy";
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        go.layer = enemyLayer >= 0 ? enemyLayer : 6;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        var firstKey = AnimationUtility.GetObjectReferenceCurve(idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
        sr.sprite = firstKey != null && firstKey.Length > 0 ? firstKey[0].value as Sprite : null;
        sr.sortingOrder = 10;

        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = colSize;
        col.offset = new Vector2(0f, colSize.y * 0.5f);   // 피벗이 발밑이라 콜라이더를 위로 올림
        return go;
    }

    static Transform AttackPoint(GameObject go, Vector2 local, string name = "AttackPoint")
    {
        var ap = new GameObject(name).transform;
        ap.SetParent(go.transform, false);
        ap.localPosition = local;
        return ap;
    }

    static void Save(GameObject go)
    {
        Directory.CreateDirectory(Prefabs);
        PrefabUtility.SaveAsPrefabAsset(go, Prefabs + go.name + ".prefab");
        Object.DestroyImmediate(go);
    }
}
#endif
