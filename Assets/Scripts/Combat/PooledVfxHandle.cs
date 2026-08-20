using UnityEngine;

public class PooledVfxHandle : MonoBehaviour
{
    public VfxPool sourcePool;
    public GameObject sourcePrefab;

    public void Release() => sourcePool.Release(sourcePrefab, gameObject);
}
