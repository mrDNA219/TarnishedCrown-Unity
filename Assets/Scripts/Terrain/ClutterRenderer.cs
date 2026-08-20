using System.Collections.Generic;
using UnityEngine;

public class ClutterRenderer : MonoBehaviour
{
    [SerializeField] MapGrid grid;
    [SerializeField] ClutterConfig[] configs;

    struct DrawCall
    {
        public Mesh mesh;
        public Material material;
        public List<Matrix4x4> matrices;
    }

    const int BatchSize = 1023;
    readonly List<DrawCall> _drawCalls = new();

    public void BuildClutter()
    {
        _drawCalls.Clear();

        var configMap = new Dictionary<TileType, ClutterConfig>();
        foreach (var config in configs)
            if (config != null) configMap[config.tileType] = config;

        var accum = new Dictionary<(Mesh, Material), List<Matrix4x4>>();

        foreach (var tile in grid.AllTiles())
        {
            if (!configMap.TryGetValue(tile.type, out var config)) continue;

            Vector3 origin = tile.WorldPosition(grid.tileSize, grid.heightStep);

            foreach (var entry in config.entries)
            {
                if (entry.mesh == null || entry.material == null) continue;

                var key = (entry.mesh, entry.material);
                if (!accum.TryGetValue(key, out var list))
                {
                    list = new List<Matrix4x4>();
                    accum[key] = list;
                }

                for (int i = 0; i < entry.countPerTile; i++)
                {
                    float hx = Hash(tile.gridPosition.x, tile.gridPosition.y, i * 4);
                    float hz = Hash(tile.gridPosition.x, tile.gridPosition.y, i * 4 + 1);
                    float hs = Hash(tile.gridPosition.x, tile.gridPosition.y, i * 4 + 2);
                    float hr = Hash(tile.gridPosition.x, tile.gridPosition.y, i * 4 + 3);

                    Vector3 pos = origin + new Vector3(
                        (hx - 0.5f) * grid.tileSize * 0.85f,
                        entry.yOffset,
                        (hz - 0.5f) * grid.tileSize * 0.85f
                    );

                    float scale = Mathf.Lerp(entry.scaleRange.x, entry.scaleRange.y, hs);
                    Quaternion offset = Quaternion.Euler(entry.rotationOffset);
                    Quaternion rot = entry.randomRotateY
                        ? offset * Quaternion.Euler(0f, hr * 360f, 0f)
                        : offset;

                    list.Add(Matrix4x4.TRS(pos, rot, Vector3.one * scale));
                }
            }
        }

        foreach (var kvp in accum)
        {
            var matrices = kvp.Value;
            for (int start = 0; start < matrices.Count; start += BatchSize)
            {
                int count = Mathf.Min(BatchSize, matrices.Count - start);
                _drawCalls.Add(new DrawCall
                {
                    mesh = kvp.Key.Item1,
                    material = kvp.Key.Item2,
                    matrices = matrices.GetRange(start, count)
                });
            }
        }
    }

    void Update()
    {
        foreach (var dc in _drawCalls)
            Graphics.DrawMeshInstanced(dc.mesh, 0, dc.material, dc.matrices);
    }

    //This is a good hash!
    static float Hash(int x, int y, int idx)
    {
        int n = x * 73856093 ^ y * 19349663 ^ idx * 83492791;
        n = (n << 13) ^ n;
        return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647.0f;
    }
}
