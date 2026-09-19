using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverManager : MonoBehaviour
{
    private bool isGameOver = false;

    // 게임오버 화면 표시 함수
    public void ShowGameOver()
    {
        isGameOver = true;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (!isGameOver) return;

        if (Input.GetMouseButtonDown(0))  // 마우스 클릭 체크
        {
            // 타이틀 씬으로 이동 (씬 이름이 정확한지 확인할 것)
            SceneManager.LoadScene("TitleScene");
        }
    }
}
