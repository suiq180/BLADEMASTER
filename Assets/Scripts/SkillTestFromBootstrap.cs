using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// SkillTestEntry 씬의 단일 오브젝트에 붙입니다. 게임 씬으로 넘기며 샌드박스 플래그를 켭니다.
/// </summary>
[DefaultExecutionOrder(-800)]
public class SkillTestFromBootstrap : MonoBehaviour
{
    [SerializeField] string gameSceneName = "GameScene";

    void Awake()
    {
        SkillTestSession.EnterSkillSandboxMode();
        AudioManager.EnsureExists();
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }
}
