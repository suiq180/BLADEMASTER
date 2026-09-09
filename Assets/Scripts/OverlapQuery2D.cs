using UnityEngine;

/// <summary>
/// Unity 6에서 사용중단된 <c>Physics2D.Overlap*NonAlloc(레이어마스크 오버로드)</c>의 대체.
/// ContactFilter2D를 매번 구성하는 상용구를 한 곳에 모은다. 결과 버퍼는 기존
/// <c>Collider2D[]</c> 스크래치 배열을 그대로 재사용한다(비할당).
///
/// 동작 동등성: 레이어마스크 필터 + 트리거 히트 여부는 전역
/// <c>Physics2D.queriesHitTriggers</c> 설정을 그대로 따른다(구 NonAlloc과 동일).
/// </summary>
public static class OverlapQuery2D
{
    static ContactFilter2D MakeFilter(int layerMask)
    {
        var f = new ContactFilter2D();
        f.useTriggers = Physics2D.queriesHitTriggers;
        f.SetLayerMask(layerMask);
        return f;
    }

    public static int Circle(Vector2 point, float radius, int layerMask, Collider2D[] results)
        => Physics2D.OverlapCircle(point, radius, MakeFilter(layerMask), results);

    public static int Box(Vector2 point, Vector2 size, float angle, int layerMask, Collider2D[] results)
        => Physics2D.OverlapBox(point, size, angle, MakeFilter(layerMask), results);
}

