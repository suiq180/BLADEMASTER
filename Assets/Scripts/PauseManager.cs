using UnityEngine;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    public GameObject grayOverlayUI; // ȸ���� UI ������Ʈ (Canvas Image ��)

    private bool isPaused = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        isPaused = !isPaused;

        if (grayOverlayUI == null)
        {
            Time.timeScale = isPaused ? 0f : 1f;
            return;
        }

        if (isPaused)
        {
            Time.timeScale = 0f;
            grayOverlayUI.SetActive(true);
        }
        else
        {
            Time.timeScale = 1f;
            grayOverlayUI.SetActive(false);
        }
    }
}
