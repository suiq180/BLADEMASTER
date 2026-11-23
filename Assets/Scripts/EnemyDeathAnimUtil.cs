using System.Collections;
using UnityEngine;

/// <summary>
/// 적 사망 시 공격 애니가 고정되는 문제 완화: 트리거·불 초기화, 사망 전환 보조, 코루틴으로 Animator 정지 시점 분리.
/// </summary>
public static class EnemyDeathAnimUtil
{
    public static void ResetCombatAnimatorParams(Animator anim)
    {
        if (anim == null) return;

        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool)
            {
                if (p.name == "isAttacking")
                    anim.SetBool(p.name, false);
                continue;
            }

            if (p.type != AnimatorControllerParameterType.Trigger)
                continue;

            switch (p.name)
            {
                case "isAttacking":
                case "Attack":
                case "Attack1":
                case "Attack2":
                case "Attack3":
                case "TakeHit":
                case "isHurt":
                    anim.ResetTrigger(p.name);
                    break;
            }
        }
    }

    /// <summary>컨트롤러가 가진 트리거 순으로 사망 전환 시도 후, 상태 이름 재생 차선.</summary>
    public static bool SetDeathTriggerOrPlay(Animator anim)
    {
        if (anim == null) return false;

        ResetCombatAnimatorParams(anim);

        if (TrySetTriggerIfExists(anim, "Death")) return true;
        if (TrySetTriggerIfExists(anim, "isDead")) return true;
        if (TrySetTriggerIfExists(anim, "Dead")) return true;

        return TryPlayState(anim, "Death")
            || TryPlayState(anim, "Dead")
            || TryPlayState(anim, "isDead");
    }

    static bool TrySetTriggerIfExists(Animator anim, string name)
    {
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Trigger && p.name == name)
            {
                anim.SetTrigger(name);
                return true;
            }
        }
        return false;
    }

    public static bool TryPlayState(Animator anim, string stateName)
    {
        if (anim == null || string.IsNullOrEmpty(stateName)) return false;
        int hash = Animator.StringToHash(stateName);
        if (!anim.HasState(0, hash)) return false;
        anim.Play(hash, 0, 0f);
        return true;
    }

    /// <summary>한두 프레임 애니 갱신 뒤, 현재 클립 길이(루프 제외)·최대치로 대기 후 Animator 비활성.</summary>
    public static IEnumerator FreezeAnimatorAfterDeath(Animator anim, float fallbackSeconds = 0.5f)
    {
        if (anim == null)
            yield break;

        yield return null;
        anim.Update(0f);
        yield return null;

        if (!anim.isActiveAndEnabled || !anim.gameObject.activeInHierarchy)
            yield break;

        float wait = Mathf.Clamp(fallbackSeconds, 0.12f, 2.5f);
        var si = anim.GetCurrentAnimatorStateInfo(0);
        if (si.length > 0.03f && !si.loop)
            wait = Mathf.Clamp(si.length, 0.12f, 2.5f);

        yield return new WaitForSeconds(wait);

        anim.enabled = false;
    }

    /// <summary>2D 측면뷰 적 사체가 회전해 공격 프레임이 눕는 현상 완화.</summary>
    public static void SnapUprightFacingScale(Transform t)
    {
        if (t == null) return;
        Vector3 e = t.eulerAngles;
        t.rotation = Quaternion.Euler(0f, e.y, 0f);
    }

    /// <summary>플래시/사운드용으로 짧게 남기고 Hierarchy에서 제거합니다.</summary>
    public const float DespawnResidualSeconds = 0.06f;

    /// <summary>보완목록 FX-5: 사망 애니가 끝난 뒤 시체를 바로 지우지 않고 이만큼 서서히 투명하게.</summary>
    public const float DeathFadeSeconds = 0.3f;

    /// <summary>사망 애니 대기 후 <see cref="Object.Destroy(UnityEngine.Object,float)"/>.</summary>
    public static IEnumerator RunDeathThenVanish(
        MonoBehaviour host,
        Animator animator,
        float freezeFallbackSeconds,
        float residualDestroyDelay = DespawnResidualSeconds)
    {
        if (host == null) yield break;

        yield return FreezeAnimatorAfterDeath(animator, freezeFallbackSeconds);

        if (host == null || host.gameObject == null)
            yield break;

        SnapUprightFacingScale(host.transform);

        // 보완목록 FX-5: 0.3초 페이드아웃 후 제거(갑자기 사라지지 않게)
        var renderers = host.GetComponentsInChildren<SpriteRenderer>();
        var startColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) startColors[i] = renderers[i].color;
        for (float t = 0f; t < DeathFadeSeconds; t += Time.deltaTime)
        {
            if (host == null) yield break;
            float a = 1f - t / DeathFadeSeconds;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = new Color(startColors[i].r, startColors[i].g, startColors[i].b, startColors[i].a * a);
            yield return null;
        }

        if (host == null || host.gameObject == null)
            yield break;
        Object.Destroy(host.gameObject, Mathf.Max(0f, residualDestroyDelay));
    }
}
