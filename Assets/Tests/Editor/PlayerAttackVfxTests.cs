using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 공격 시 VFX 인스턴스가 동기적으로 생성되는지 검증 (휘두르기 시작 타이밍 = Attack() 진입).
/// </summary>
public class PlayerAttackVfxTests
{
    [Test]
    public void Attack_InstantiatesEffectPrefabAtSwingStart()
    {
        var playerGo = new GameObject("TestPlayer");
        playerGo.AddComponent<Animator>();

        var attackPoint = new GameObject("AttackPoint");
        attackPoint.transform.SetParent(playerGo.transform);
        attackPoint.transform.localPosition = new Vector3(1f, 0f, 0f);

        var vfxTemplate = new GameObject("VfxTemplate");
        vfxTemplate.AddComponent<ParticleSystem>();

        var pc = playerGo.AddComponent<PlayerController>();
        pc.attackPoint = attackPoint.transform;
        pc.attackEffectPrefab = vfxTemplate;
        // EditMode에선 Awake가 돌지 않아 체력이 0 → IsDead로 Attack()이 바로 빠져나감. 살아 있는 상태로 맞춤.
        const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(PlayerController).GetField("currentHealth", Priv).SetValue(pc, 100);
        typeof(PlayerController).GetField("anim", Priv).SetValue(pc, playerGo.GetComponent<Animator>());

        int before = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include).Length;

        pc.Attack();

        int after = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include).Length;

        Assert.Greater(after, before, "Attack() should Instantiate attackEffectPrefab immediately (swing start).");

        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
        {
            if (go.name.Contains("(Clone)") && go.GetComponent<ParticleSystem>() != null)
                Object.DestroyImmediate(go);
        }

        Object.DestroyImmediate(vfxTemplate);
        Object.DestroyImmediate(playerGo);
        var pool = Object.FindAnyObjectByType<VfxPool>(FindObjectsInactive.Include);
        if (pool != null) Object.DestroyImmediate(pool.gameObject);
    }
}
