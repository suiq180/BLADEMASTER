using System.Collections.Generic;
using UnityEngine;

public static class EnemyProjectilePool
{
    static readonly Dictionary<GameObject, Queue<GameObject>> poolByPrefab = new Dictionary<GameObject, Queue<GameObject>>();
    static readonly Dictionary<GameObject, GameObject> activeInstanceToPrefab = new Dictionary<GameObject, GameObject>();

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        if (!poolByPrefab.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            poolByPrefab[prefab] = queue;
        }

        GameObject go = null;
        while (queue.Count > 0 && go == null)
            go = queue.Dequeue();

        if (go == null)
            go = Object.Instantiate(prefab);

        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);

        activeInstanceToPrefab[go] = prefab;
        return go;
    }

    public static void Release(GameObject instance)
    {
        if (instance == null) return;

        if (!activeInstanceToPrefab.TryGetValue(instance, out GameObject prefab))
        {
            Object.Destroy(instance);
            return;
        }

        activeInstanceToPrefab.Remove(instance);
        if (!poolByPrefab.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            poolByPrefab[prefab] = queue;
        }

        instance.SetActive(false);
        queue.Enqueue(instance);
    }
}
