using System.Collections;
using TMPro;
using UnityEngine;

/// 콤보 반응 발동 시 월드 스페이스에 뜨는 반응명 플로팅 텍스트. 프리팹 없이 런타임 생성.
public static class ComboReactionPopup
{
    const float RiseDistance = 0.85f;
    const float Lifetime = 0.9f;
    const int SortingOrder = 500;

    public static void Spawn(Vector3 worldPos, string label, Color color)
    {
        if (string.IsNullOrEmpty(label)) return;

        var go = new GameObject("ComboReactionPopup");
        go.transform.position = worldPos;

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        // 2026-09-30 버그수정: 폰트를 지정 안 하면 기본 TMP 폰트(한글 글리프 없음)라 반응명이 □□□로 깨짐.
        tmp.font = HudFontResolver.GetFont();
        tmp.text = label;
        tmp.color = color;
        tmp.fontSize = 4.2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.outlineWidth = 0.18f;
        tmp.outlineColor = new Color(0f, 0f, 0f, 0.75f);
        tmp.fontStyle = FontStyles.Bold;

        Renderer renderer = tmp.renderer;
        if (renderer != null)
            renderer.sortingOrder = SortingOrder;

        var runner = go.AddComponent<ComboReactionPopupRunner>();
        runner.Begin(tmp);
    }

    class ComboReactionPopupRunner : MonoBehaviour
    {
        public void Begin(TextMeshPro tmp) => StartCoroutine(Animate(tmp));

        IEnumerator Animate(TextMeshPro tmp)
        {
            Vector3 start = transform.position;
            Vector3 end = start + Vector3.up * RiseDistance;
            Color baseColor = tmp.color;
            float t = 0f;

            while (t < Lifetime)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / Lifetime);
                transform.position = Vector3.Lerp(start, end, n);
                float alpha = n < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (n - 0.55f) / 0.45f);
                tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
