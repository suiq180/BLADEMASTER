using UnityEngine;

/// 플레이어·스킬이 읽는 조작 입력의 단일 통로. 평소엔 키보드 그대로,
/// 어트랙트 모드(보완목록 BT-1) 데모 중에는 <see cref="AttractBot"/>가 대신 누른다.
public static class PlayerInputSource
{
    /// 데모 봇. null이면 키보드.
    public static AttractBot Bot;

    public static bool Down(KeyCode key) => Bot != null ? Bot.Pressed(key) : Input.GetKeyDown(key);

    /// 좌우 이동(-1/0/1)
    public static float Horizontal
    {
        get
        {
            if (Bot != null) return Bot.Horizontal;
            if (Input.GetKey(KeyCode.LeftArrow)) return -1f;
            if (Input.GetKey(KeyCode.RightArrow)) return 1f;
            return 0f;
        }
    }
}
