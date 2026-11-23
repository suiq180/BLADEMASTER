using TMPro;
using UnityEngine;

/// 보완목록 FX-2: 적 공격 직전 머리 위에 노란 "!"를 잠깐 띄움. 공격이 억울하지 않게 하는 예고.
/// 적마다 한 개를 붙여 재사용(필요할 때 AddComponent). 피격 깜빡임(스프라이트 색)과 겹치지 않게 글자로 표시.
[DisallowMultipleComponent]
public class EnemyAttackTelegraph : MonoBehaviour
{
    /// 일반 몹 공통 예고 시간(초). 공격 판정이 이만큼 늦어진다.
    public const float DefaultDuration = 0.25f;

    const float FontSize = 5f;
    const int SortingOrder = 490;   // 데미지 숫자(500)보다 아래
    static readonly Color MarkColor = new Color(1f, 0.85f, 0.2f, 1f);

    TextMeshPro mark;
    Collider2D body;   // 스프라이트 경계는 투명 여백이 커서 몸통 콜라이더 위쪽을 기준으로 함
    float hideAt;

    /// 지금 "!"가 떠 있는지(어트랙트 봇이 피할 때 봄)
    public bool IsShowing => mark != null && mark.gameObject.activeSelf;

    public static void Show(GameObject enemy, float duration)
    {
        if (enemy == null || duration <= 0f) return;
        var t = enemy.GetComponent<EnemyAttackTelegraph>() ?? enemy.AddComponent<EnemyAttackTelegraph>();
        t.ShowFor(duration);
    }

    public static void Hide(GameObject enemy)
    {
        if (enemy != null && enemy.TryGetComponent<EnemyAttackTelegraph>(out var t)) t.hideAt = 0f;
    }

    void ShowFor(float duration)
    {
        if (mark == null) CreateMark();
        hideAt = Time.time + duration;
        mark.gameObject.SetActive(true);
        Place();
    }

    void CreateMark()
    {
        body = GetComponent<Collider2D>();
        var go = new GameObject("AttackTelegraph");
        // 부모를 두지 않음: 적은 좌우 반전에 localScale.x를 쓰는 AI가 있어 글자가 뒤집히거나 커짐
        mark = go.AddComponent<TextMeshPro>();
        mark.font = HudFontResolver.GetFont();
        mark.text = "!";
        mark.fontSize = FontSize;
        mark.fontStyle = FontStyles.Bold;
        mark.alignment = TextAlignmentOptions.Center;
        mark.enableWordWrapping = false;
        mark.color = MarkColor;
        mark.outlineWidth = 0.25f;
        mark.outlineColor = new Color(0f, 0f, 0f, 0.9f);
        mark.renderer.sortingOrder = SortingOrder;
        go.SetActive(false);
    }

    void LateUpdate()
    {
        if (mark == null || !mark.gameObject.activeSelf) return;
        // 시간이 끝났거나 죽어서 콜라이더가 꺼졌으면 숨김
        if (Time.time >= hideAt || (body != null && !body.enabled)) { mark.gameObject.SetActive(false); return; }
        Place();
        // 살짝 커졌다 줄어드는 맥박(0.12초 주기)
        mark.transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.time * 52f));
    }

    void Place()
    {
        Vector3 top = body != null ? new Vector3(body.bounds.center.x, body.bounds.max.y, 0f) : transform.position + Vector3.up;
        mark.transform.position = top + new Vector3(0f, 0.45f, 0f);
    }

    void OnDisable()
    {
        if (mark != null) mark.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (mark != null) Destroy(mark.gameObject);
    }
}
