using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VfxPool : MonoBehaviour
{
    static VfxPool instance;
    readonly Dictionary<GameObject, Queue<GameObject>> poolByPrefab = new Dictionary<GameObject, Queue<GameObject>>();
    readonly Dictionary<GameObject, GameObject> instanceToPrefab = new Dictionary<GameObject, GameObject>();

    static VfxPool Instance
    {
        get
        {
            if (instance != null) return instance;

            GameObject root = new GameObject("[VfxPool]");
            if (Application.isPlaying) DontDestroyOnLoad(root);   // EditMode 테스트에선 호출 불가
            instance = root.AddComponent<VfxPool>();
            return instance;
        }
    }

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float autoReleaseAfterSeconds)
    {
        if (prefab == null) return null;

        VfxPool pool = Instance;
        if (!pool.poolByPrefab.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pool.poolByPrefab[prefab] = queue;
        }

        GameObject go = null;
        while (queue.Count > 0 && go == null)
            go = queue.Dequeue();

        if (go == null)
        {
            go = Instantiate(prefab);
            pool.instanceToPrefab[go] = prefab;
            var tag = go.GetComponent<PooledVfxTag>();
            if (tag == null) tag = go.AddComponent<PooledVfxTag>();
        }

        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);

        ParticleSystem[] particleSystems = go.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            particleSystems[i].Clear(true);
            particleSystems[i].Play(true);
        }

        var autoRelease = go.GetComponent<PooledVfxAutoRelease>();
        if (autoRelease == null) autoRelease = go.AddComponent<PooledVfxAutoRelease>();
        autoRelease.Begin(Mathf.Max(0.01f, autoReleaseAfterSeconds));

        return go;
    }

    public static void Release(GameObject go)
    {
        if (go == null || instance == null) return;
        if (!go.activeSelf) return;

        if (!instance.instanceToPrefab.TryGetValue(go, out GameObject prefab))
        {
            Destroy(go);
            return;
        }

        if (!instance.poolByPrefab.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            instance.poolByPrefab[prefab] = queue;
        }

        go.SetActive(false);
        queue.Enqueue(go);
    }
}

public class PooledVfxTag : MonoBehaviour { }

public class PooledVfxAutoRelease : MonoBehaviour
{
    Coroutine routine;

    public void Begin(float delay)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ReleaseRoutine(delay));
    }

    IEnumerator ReleaseRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        VfxPool.Release(gameObject);
        routine = null;
    }
}
