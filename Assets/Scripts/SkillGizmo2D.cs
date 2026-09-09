using UnityEngine;

/// <summary>2D 스킬 범위 기즈모 공용(씬 뷰에서 박스·원을 일관되게 그림).</summary>
public static class SkillGizmo2D
{
    /// <param name="halfExtents">Physics2D.OverlapBox와 동일한 반축 길이.</param>
    public static void DrawWireBox(Vector2 center, Vector2 halfExtents, float angleDeg, Color color)
    {
        Color prev = Gizmos.color;
        Gizmos.color = color;
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(new Vector3(center.x, center.y, 0f), Quaternion.Euler(0f, 0f, angleDeg), Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(halfExtents.x * 2f, halfExtents.y * 2f, 0.01f));
        Gizmos.matrix = old;
        Gizmos.color = prev;
    }

    public static void DrawWireCircle(Vector2 center, float radius, Color color, int segments = 32)
    {
        Color prev = Gizmos.color;
        Gizmos.color = color;
        float r = Mathf.Max(0.01f, radius);
        Vector3 prevP = new Vector3(center.x + r, center.y, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float t = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 p = new Vector3(center.x + Mathf.Cos(t) * r, center.y + Mathf.Sin(t) * r, 0f);
            Gizmos.DrawLine(prevP, p);
            prevP = p;
        }
        Gizmos.color = prev;
    }
}
