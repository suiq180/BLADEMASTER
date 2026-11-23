#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// 맵 보스 3종 임포트(맵별 몬스터·보스 기획서 §2.3·§7). 원본: Evil Wizard 3·2(LuizMelo, CC0), Boss Demon Slime FREE(chierit, CC BY 4.0).
/// 컨트롤러는 전환 없이 상태만 두고, MapBossBase가 Animator.Play(상태 이름)으로 직접 재생한다.
/// 결과: Resources/Bosses/Boss_Necromancer·Boss_ShadowWizard·Boss_Demon.prefab
public static class MapBossImport
{
    const string Src = "../../_다운로드에셋/extracted/";
    const string Art = "Assets/Art/Enemies/Bosses/";
    const string AnimDir = "Assets/Resources/BM/Bosses/";
    const string PrefabDir = "Assets/Resources/Bosses/";

    static string Abs(string rel) => Path.GetFullPath(Path.Combine(Application.dataPath, Src, rel));

    [MenuItem("BLADEMASTER/에셋 임포트/맵 보스 3종")]
    public static void ImportAll()
    {
        Necromancer();
        ShadowWizard();
        Demon();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[MapBossImport] 맵 보스 3종 임포트 완료");
    }

    // ───────── 맵 1 · 강령술사 (Evil Wizard 3, 140px, 오른쪽을 봄) ─────────
    static void Necromancer()
    {
        const string s = "Evil Wizard 3/Evil Wizard 3/Sprites/";
        var pivot = new Vector2(74, 43);
        Sprite[] S(string f) => BMSheetImporter.ImportSheet(Abs(s + f + ".png"), Art + "Necromancer/" + f + ".png", 140, 140, pivot);
        var ctrl = Controller("Necromancer",
            ("Idle", S("Idle"), 10f, true), ("Walk", S("Walk"), 10f, true), ("Attack", S("Attack"), 12f, false),
            ("Hurt", S("Get hit"), 10f, false), ("Death", S("Death"), 10f, false));

        // 마탄(원작 투사체): Moving 4프레임 반복 + Explode 7프레임
        var mv = BMSheetImporter.ImportSheet(Abs(s + "Projectile/Moving.png"), Art + "Necromancer/Projectile Moving.png", 50, 50, new Vector2(25, 25));
        var ex = BMSheetImporter.ImportSheet(Abs(s + "Projectile/Explode.png"), Art + "Necromancer/Projectile Explode.png", 50, 50, new Vector2(25, 25));
        BossVfxImport.SaveClip("boss/necro-bolt", mv, 0.08f, true);
        BossVfxImport.SaveClip("boss/necro-bolt-explode", ex, 0.06f, false);

        var go = Body("Boss_Necromancer", ctrl, 3.8f, new Vector2(0.24f, 0.5f));
        var ai = go.AddComponent<NecromancerBossAI>();
        // §7.1 사망: CFXR2 Souls Escape(프로젝트에 있는 Cartoon FX Remaster)
        string guid = AssetDatabase.FindAssets("CFXR2 Souls Escape t:Prefab").FirstOrDefault();
        if (guid != null) ai.deathFxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        Save(go);
    }

    // ───────── 맵 2 · 그림자 마법사 (Evil Wizard 2, 250px, 오른쪽을 봄) ─────────
    static void ShadowWizard()
    {
        const string s = "EVil Wizard 2/EVil Wizard 2/Sprites/";
        var pivot = new Vector2(136, 83);
        Sprite[] S(string f) => BMSheetImporter.ImportSheet(Abs(s + f + ".png"), Art + "ShadowWizard/" + f + ".png", 250, 250, pivot);
        var ctrl = Controller("ShadowWizard",
            ("Idle", S("Idle"), 10f, true), ("Walk", S("Run"), 10f, true), ("Attack", S("Attack1"), 10f, false),
            ("Attack2", S("Attack2"), 10f, false), ("Hurt", S("Take hit"), 10f, false), ("Death", S("Death"), 8f, false),
            ("Fall", S("Fall"), 8f, true));
        // 250px 칸 안의 캐릭터가 작아(모자 포함 104px) 플레이어(약 1.0) 대비 1.6배 이상 보이게 2.2배
        var go = Body("Boss_ShadowWizard", ctrl, 2.2f, new Vector2(0.36f, 0.8f));
        go.AddComponent<ShadowWizardBossAI>();
        Save(go);
    }

    // ───────── 맵 3 · 대악마 (Demon Slime FREE, 288×160, 왼쪽을 봄) ─────────
    static void Demon()
    {
        const string sheet = "boss_demon_slime_FREE_v1.0/boss_demon_slime_FREE_v1.0/spritesheets/demon_slime_FREE_v1.0_288x160_spritesheet.png";
        // 22열 × 5줄(대기 6 · 걷기 12 · 내려베기 15 · 피격 5 · 사망 22). 빈 칸을 건너뛰면 순서대로 60장
        var all = BMSheetImporter.ImportSheet(Abs(sheet), Art + "Demon/demon_slime_FREE.png", 288, 160, new Vector2(146, 1), 100f, int.MaxValue, skipEmpty: true);
        Sprite[] Take(int from, int n) => all.Skip(from).Take(n).ToArray();
        var ctrl = Controller("Demon",
            ("Idle", Take(0, 6), 8f, true), ("Walk", Take(6, 12), 12f, true), ("Attack", Take(18, 15), 12f, false),
            ("Hurt", Take(33, 5), 10f, false), ("Death", Take(38, 22), 10f, false));
        var go = Body("Boss_Demon", ctrl, 3.6f, new Vector2(0.7f, 0.95f));
        go.AddComponent<DemonBossAI>();
        Save(go);
        string lic = Abs("boss_demon_slime_FREE_v1.0/boss_demon_slime_FREE_v1.0/license.txt");
        if (File.Exists(lic)) File.Copy(lic, Art + "Demon/license.txt", true);
    }

    // ───────── 공용 ─────────
    static AnimatorController Controller(string boss, params (string state, Sprite[] frames, float fps, bool loop)[] states)
    {
        string path = AnimDir + "BM_Boss_" + boss + ".controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
        Directory.CreateDirectory(AnimDir);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ac.layers[0].stateMachine;
        foreach (var st in states)
        {
            var clip = BMSheetImporter.MakeClip(AnimDir + boss + "_" + st.state + ".anim", st.frames, st.fps, st.loop);
            var s = sm.AddState(st.state);
            s.motion = clip;
            if (st.state == "Idle") sm.defaultState = s;
        }
        return ac;
    }

    static GameObject Body(string name, AnimatorController ctrl, float scale, Vector2 colSize)
    {
        var go = new GameObject(name);
        go.tag = "Enemy";
        int layer = LayerMask.NameToLayer("Enemy");
        go.layer = layer >= 0 ? layer : 6;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        var idle = ctrl.animationClips.FirstOrDefault(c => c.name.EndsWith("_Idle"));
        var keys = idle != null ? AnimationUtility.GetObjectReferenceCurve(idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite")) : null;
        sr.sprite = keys != null && keys.Length > 0 ? keys[0].value as Sprite : null;
        sr.sortingOrder = 11;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.mass = 50f;   // 플레이어에게 밀리지 않게
        var col = go.AddComponent<BoxCollider2D>();
        col.size = colSize;
        col.offset = new Vector2(0f, colSize.y * 0.5f);
        return go;
    }

    static void Save(GameObject go)
    {
        Directory.CreateDirectory(PrefabDir);
        PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + go.name + ".prefab");
        Object.DestroyImmediate(go);
    }
}
#endif
