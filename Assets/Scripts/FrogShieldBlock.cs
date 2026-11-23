using System.Collections;
using UnityEngine;

/// 적이 받는 최종 피해에 배율을 거는 컴포넌트(EnemyDamageBridge가 한 번 적용).
public interface IIncomingDamageModifier
{
    float IncomingDamageMultiplier(DamageInfo info);
}

/// 개구리 방패병 막기(맵별 몬스터·보스 기획서 §5.1).
/// 일정 간격마다 잠깐 멈춰 방패를 든다. 막는 동안 플레이어가 정면에 있으면 피해 −70%, 뒤에서는 그대로.
/// "뒤로 돌거나 W 관통으로 처리"를 가르치는 몹이라, 막는 중임이 보이도록 회색으로 깜빡인다.
[RequireComponent(typeof(EnemyAI))]
public class FrogShieldBlock : MonoBehaviour, IIncomingDamageModifier
{
    [Tooltip("막기 간격(초). 막기가 끝난 시점부터 셈")] public float blockInterval = 6f;
    [Tooltip("막기 지속(초)")] public float blockDuration = 2f;
    [Tooltip("정면 피해 배율(0.3 = −70%)")] [Range(0f, 1f)] public float frontDamageMultiplier = 0.3f;
    [Tooltip("플레이어가 이 거리 안에 있을 때만 막기 시작")] public float triggerRange = 4f;
    public string blockBool = "isBlocking";
    public Color blockFlashColor = new Color(0.62f, 0.62f, 0.62f, 1f);

    EnemyAI ai;
    Animator anim;
    SpriteRenderer sr;
    float nextBlockAt;
    bool blocking;

    public bool IsBlocking => blocking;

    void Awake()
    {
        ai = GetComponent<EnemyAI>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        nextBlockAt = Time.time + blockInterval * Random.Range(0.4f, 0.8f);   // 무리로 나와도 동시에 막지 않게
    }

    void Update()
    {
        if (ai == null || ai.IsDead) { if (blocking) EndBlock(); return; }
        if (blocking || Time.time < nextBlockAt || ai.IsAttacking) return;
        var p = GameRefs.GetPlayerTransform();
        if (p == null || Mathf.Abs(p.position.x - transform.position.x) > triggerRange) return;
        StartCoroutine(BlockRoutine());
    }

    IEnumerator BlockRoutine()
    {
        blocking = true;
        ai.holdPosition = true;
        SetBool(true);
        // 본체 색은 건드리지 않음(EnemyAI 피격 깜빡임·정예 금색이 원래 색을 기억함) — 뒤에 깔린 회색 윤곽만 깜빡임
        var outline = EnsureOutline();
        for (float t = 0f; t < blockDuration && !ai.IsDead; t += 0.2f)
        {
            if (outline != null) outline.enabled = Mathf.FloorToInt(t / 0.2f) % 2 == 0;
            yield return new WaitForSeconds(0.2f);
        }
        EndBlock();
    }

    SpriteRenderer outlineSr;

    SpriteRenderer EnsureOutline()
    {
        if (outlineSr != null || sr == null) return outlineSr;
        var go = new GameObject("BlockOutline");
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(1.1f, 1.06f, 1f);
        outlineSr = go.AddComponent<SpriteRenderer>();
        outlineSr.sortingLayerID = sr.sortingLayerID;
        outlineSr.sortingOrder = sr.sortingOrder - 1;
        outlineSr.color = blockFlashColor;
        outlineSr.enabled = false;
        return outlineSr;
    }

    void LateUpdate()
    {
        if (outlineSr != null && outlineSr.enabled && sr != null)
        {
            outlineSr.sprite = sr.sprite;
            outlineSr.flipX = sr.flipX;
        }
    }

    void EndBlock()
    {
        if (outlineSr != null) outlineSr.enabled = false;
        blocking = false;
        if (ai != null) ai.holdPosition = false;
        SetBool(false);
        nextBlockAt = Time.time + blockInterval;
    }

    void SetBool(bool on)
    {
        if (anim == null) return;
        foreach (var prm in anim.parameters)
            if (prm.name == blockBool && prm.type == AnimatorControllerParameterType.Bool) { anim.SetBool(blockBool, on); return; }
    }

    public float IncomingDamageMultiplier(DamageInfo info)
    {
        if (!blocking || info.source == DamageSource.Bleed) return 1f;
        var p = PlayerController.Instance;
        if (p == null) return frontDamageMultiplier;
        float facing = Mathf.Sign(transform.localScale.x);                  // EnemyAI.FlipSprite: +면 오른쪽을 봄
        float toPlayer = Mathf.Sign(p.transform.position.x - transform.position.x);
        return facing == toPlayer ? frontDamageMultiplier : 1f;
    }
}
