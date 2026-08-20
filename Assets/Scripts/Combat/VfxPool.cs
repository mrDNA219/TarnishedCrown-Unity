using System;
using System.Collections.Generic;
using UnityEngine;

public class VfxPool : MonoBehaviour
{
    [Serializable]
    public struct Prewarm
    {
        public GameObject prefab;
        public int count;
    }

    [Tooltip("Populate once VFX prefabs exist — pre-instantiates this many inactive instances per prefab.")]
    public Prewarm[] prewarm;

    readonly Dictionary<GameObject, Stack<GameObject>> _pools = new();

    void Awake()
    {
        if (prewarm == null) return;

        foreach (Prewarm entry in prewarm)
        {
            if (entry.prefab == null) continue;
            Stack<GameObject> stack = GetOrCreateStack(entry.prefab);
            for (int i = 0; i < entry.count; i++)
                stack.Push(CreateInstance(entry.prefab));
        }
    }

    public GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        Stack<GameObject> stack = GetOrCreateStack(prefab);
        GameObject instance = stack.Count > 0 ? stack.Pop() : CreateInstance(prefab);

        instance.transform.SetPositionAndRotation(pos, rot);
        instance.SetActive(true);
        return instance;
    }

    public void Release(GameObject prefab, GameObject instance)
    {
        instance.SetActive(false);
        instance.transform.SetParent(transform, false);
        GetOrCreateStack(prefab).Push(instance);
    }

    Stack<GameObject> GetOrCreateStack(GameObject prefab)
    {
        if (!_pools.TryGetValue(prefab, out Stack<GameObject> stack))
        {
            stack = new Stack<GameObject>();
            _pools[prefab] = stack;
        }
        return stack;
    }

    GameObject CreateInstance(GameObject prefab)
    {
        GameObject instance = Instantiate(prefab, transform);
        instance.SetActive(false);

        PooledVfxHandle handle = instance.GetComponent<PooledVfxHandle>();
        if (handle == null) handle = instance.AddComponent<PooledVfxHandle>();
        handle.sourcePool = this;
        handle.sourcePrefab = prefab;

        return instance;
    }
}
