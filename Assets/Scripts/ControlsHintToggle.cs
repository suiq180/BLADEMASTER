using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ControlsHintToggle : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.F1;
    public bool visibleByDefault = false;

    GameObject targetHintObject;
    bool isVisible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        GameObject go = new GameObject("[ControlsHintToggle]");
        DontDestroyOnLoad(go);
        go.AddComponent<ControlsHintToggle>();
    }

    void Awake()
    {
        isVisible = visibleByDefault;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        ResolveTargetHintObject();
        ApplyVisibility();
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            isVisible = !isVisible;
            ApplyVisibility();
        }

        if (targetHintObject == null)
        {
            ResolveTargetHintObject();
            ApplyVisibility();
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResolveTargetHintObject();
        ApplyVisibility();
    }

    void ResolveTargetHintObject()
    {
        targetHintObject = null;

        TMP_Text[] tmps = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        for (int i = 0; i < tmps.Length; i++)
        {
            if (IsControlsHint(tmps[i] != null ? tmps[i].text : null))
            {
                targetHintObject = tmps[i].gameObject;
                return;
            }
        }

        Text[] texts = FindObjectsByType<Text>(FindObjectsInactive.Include);
        for (int i = 0; i < texts.Length; i++)
        {
            if (IsControlsHint(texts[i] != null ? texts[i].text : null))
            {
                targetHintObject = texts[i].gameObject;
                return;
            }
        }
    }

    bool IsControlsHint(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        return (text.Contains("Attack = z") || text.Contains("Attack = a")) && text.Contains("Jump  = c");
    }

    void ApplyVisibility()
    {
        if (targetHintObject != null)
            targetHintObject.SetActive(isVisible);
    }
}
