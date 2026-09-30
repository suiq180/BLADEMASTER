using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 스킬을 처음 습득했을 때 화면 상단에 짧게 뜨는 확인 토스트. 프리팹 없이 런타임 생성.
/// 처음 보는 플레이어가 3택 선택 직후 "이제 뭘 할 수 있게 됐는지" 놓치지 않게 하기 위함.
/// </summary>
public class SkillUnlockToast : MonoBehaviour
{
    const float ShowDuration = 2.2f;
    const float FadeDuration = 0.35f;

    static SkillUnlockToast instance;

    public static void Show(string message)
    {
        if (string.IsNullOrEmpty(message)) return;

        if (instance != null)
            Destroy(instance.gameObject);

        var root = new GameObject("SkillUnlockToast (Runtime)");
        instance = root.AddComponent<SkillUnlockToast>();
        instance.Build(root, message);
    }

    void Build(GameObject root, string message)
    {
        var canvasGo = new GameObject("Canvas");
        canvasGo.transform.SetParent(root.transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = HudFontResolver.GetLegacyFont();

        var box = NewChild(canvasGo.transform, "Box");
        var boxImg = box.gameObject.AddComponent<Image>();
        boxImg.color = new Color(0.05f, 0.08f, 0.14f, 0.88f);
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        box.sizeDelta = new Vector2(560f, 64f);
        box.anchoredPosition = new Vector2(0f, -170f);

        var text = NewChild(box, "Text");
        var t = text.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = message;
        t.fontSize = 30;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.65f, 0.95f, 1f, 1f);
        Stretch(text);

        var group = box.gameObject.AddComponent<CanvasGroup>();
        StartCoroutine(FadeRoutine(group));
    }

    IEnumerator FadeRoutine(CanvasGroup group)
    {
        group.alpha = 0f;
        float t = 0f;
        while (t < FadeDuration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(t / FadeDuration);
            yield return null;
        }
        group.alpha = 1f;

        yield return new WaitForSecondsRealtime(ShowDuration);

        t = 0f;
        while (t < FadeDuration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(t / FadeDuration);
            yield return null;
        }

        if (instance == this) instance = null;
        Destroy(gameObject);
    }

    static RectTransform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
