using System.Collections;
using UnityEngine;

/// <summary>수평 이동 속도가 일정 이상(대시·이동속도 스탯 중첩)이면 짧게 사라지는 스프라이트 잔상을 남긴다.</summary>
public class PlayerSpeedAfterimage : MonoBehaviour
{
    [Tooltip("이 수평 속도(유닛/초)를 넘으면 잔상이 생깁니다. 기본 이동속도(6.2)보다 빠르고 대시(13.5)는 확실히 넘도록 기본값을 잡음.")]
    public float speedThreshold = 9f;
    [Tooltip("잔상 1장을 남기는 간격(초). 짧을수록 촘촘합니다.")]
    public float spawnInterval = 0.045f;
    [Tooltip("잔상 한 장이 다 사라지기까지 걸리는 시간(초).")]
    public float fadeDuration = 0.25f;
    [Tooltip("잔상 색(알파는 시작 투명도, 페이드로 0까지 감소).")]
    public Color afterimageColor = new Color(0.55f, 0.85f, 1f, 0.45f);

    Rigidbody2D rb;
    SpriteRenderer sprite;
    float nextSpawnTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (rb == null || sprite == null || sprite.sprite == null) return;
        if (Mathf.Abs(rb.linearVelocity.x) < speedThreshold) return;
        if (Time.time < nextSpawnTime) return;

        nextSpawnTime = Time.time + spawnInterval;
        SpawnGhost();
    }

    void SpawnGhost()
    {
        var go = new GameObject("PlayerAfterimage");
        go.transform.SetPositionAndRotation(transform.position, transform.rotation);
        go.transform.localScale = transform.localScale;

        var ghostSr = go.AddComponent<SpriteRenderer>();
        ghostSr.sprite = sprite.sprite;
        ghostSr.flipX = sprite.flipX;
        ghostSr.flipY = sprite.flipY;
        ghostSr.color = afterimageColor;
        ghostSr.sortingLayerID = sprite.sortingLayerID;
        ghostSr.sortingOrder = sprite.sortingOrder - 1;

        StartCoroutine(FadeAndDestroy(go, ghostSr));
    }

    IEnumerator FadeAndDestroy(GameObject go, SpriteRenderer ghostSr)
    {
        float startAlpha = afterimageColor.a;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            Color c = ghostSr.color;
            c.a = Mathf.Lerp(startAlpha, 0f, t / fadeDuration);
            ghostSr.color = c;
            yield return null;
        }

        Destroy(go);
    }
}
