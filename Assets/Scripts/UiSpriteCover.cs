using UnityEngine;
using UnityEngine.UI;

/// <summary>UI Image를 프레임에 꽉 채우도록 스케일(cover, 잘림 허용).</summary>
[RequireComponent(typeof(Image))]
public class UiSpriteCover : MonoBehaviour
{
    [SerializeField] RectTransform frame;
    public Vector2 padding = new Vector2(8f, 8f);

    Image image;
    RectTransform self;

    void Awake()
    {
        image = GetComponent<Image>();
        self = transform as RectTransform;
        if (frame == null && transform.parent is RectTransform parentRt)
            frame = parentRt;
    }

    public void Apply(Sprite sprite)
    {
        if (image == null)
            image = GetComponent<Image>();

        if (self == null)
            self = transform as RectTransform;

        image.sprite = sprite;
        image.preserveAspect = false;
        image.type = Image.Type.Simple;
        image.color = sprite != null ? Color.white : new Color(0.22f, 0.26f, 0.32f, 1f);

        if (sprite == null || frame == null)
            return;

        Canvas.ForceUpdateCanvases();
        Vector2 frameSize = frame.rect.size - padding;
        if (frameSize.x <= 1f || frameSize.y <= 1f)
            return;

        Vector2 spriteSize = sprite.rect.size;
        if (spriteSize.x <= 1f || spriteSize.y <= 1f)
            return;

        self.anchorMin = new Vector2(0.5f, 0.5f);
        self.anchorMax = new Vector2(0.5f, 0.5f);
        self.pivot = new Vector2(0.5f, 0.5f);
        self.anchoredPosition = Vector2.zero;
        self.sizeDelta = spriteSize;

        float scale = Mathf.Max(frameSize.x / spriteSize.x, frameSize.y / spriteSize.y);
        self.localScale = new Vector3(scale, scale, 1f);
    }

    public static UiSpriteCover Bind(Image target, RectTransform coverFrame)
    {
        var cover = target.GetComponent<UiSpriteCover>();
        if (cover == null)
            cover = target.gameObject.AddComponent<UiSpriteCover>();

        cover.image = target;
        cover.self = target.rectTransform;
        cover.frame = coverFrame;
        return cover;
    }
}
