using UnityEngine;

/// 픽셀 이펙트 한 종류(PVFX·Lucifer 등). Resources/BM/Vfx/에 두고 이름으로 불러 쓴다(<see cref="PixelVfx"/>).
/// 이름 규칙: PVFX는 "family/effect"(예: "shadow/curse"), lit 버전은 뒤에 "@lit".
[CreateAssetMenu(menuName = "BLADEMASTER/Pixel Vfx Clip")]
public class PixelVfxClip : ScriptableObject
{
    public string effectName;
    public Sprite[] frames;
    [Tooltip("프레임당 시간(초). PVFX manifest의 duration")] public float frameTime = 0.07f;
    [Tooltip("반복 이펙트(장판·오라). Play에서 지속 시간을 주면 그동안 반복")] public bool loop;
}
