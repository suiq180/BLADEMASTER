using UnityEngine;
using UnityEngine.EventSystems;

/// 보완목록 UI-11: 버튼에 마우스를 올리면 살짝 커짐(일시정지 중에도 동작하게 실시간). 누르면 잠깐 작아짐.
/// 코드로 만드는 버튼에 <c>go.AddComponent&lt;ButtonHoverScale&gt;()</c>만 붙이면 됨.
public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.05f;
    const float Speed = 18f;

    Vector3 baseScale = Vector3.one;
    float target = 1f;
    bool hovered;

    void Awake() => baseScale = transform.localScale;

    public void OnPointerEnter(PointerEventData e) { hovered = true; target = hoverScale; }
    public void OnPointerExit(PointerEventData e) { hovered = false; target = 1f; }
    public void OnPointerDown(PointerEventData e) => target = 0.97f;
    public void OnPointerUp(PointerEventData e) => target = hovered ? hoverScale : 1f;

    void OnDisable()
    {
        hovered = false;
        target = 1f;
        transform.localScale = baseScale;
    }

    void Update()
    {
        float cur = transform.localScale.x / Mathf.Max(0.0001f, baseScale.x);
        if (Mathf.Abs(cur - target) < 0.001f) return;
        float next = Mathf.Lerp(cur, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime));
        transform.localScale = baseScale * next;
    }
}
