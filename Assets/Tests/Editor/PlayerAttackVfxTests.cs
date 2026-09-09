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
    }
}
