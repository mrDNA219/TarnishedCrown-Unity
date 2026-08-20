using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using System;

public class MapGrid : MonoBehaviour
{
    private Dictionary<Vector2Int, Tile> tiles = new();
    [Header("Grid dimensions")]
    public int width = 16;
    public int depth = 24;
    [Header("World scale")]
    public float tileSize = 1f;
    [Header("Generation")]
    public int noiseSeed = 0;
    public BiomeData biome;

    public float heightStep => biome.heightStep;
    public int minHeight => biome.minHeight;
    public int maxHeight => biome.maxHeight;

    public Tile GetTile(Vector2Int pos) =>
        tiles.TryGetValue(pos, out var t) ? t : null;

    public bool HasTile(Vector2Int pos) => tiles.ContainsKey(pos);

    public Vector3 TileWorldPos(Vector2Int pos)
    {
        Tile tile = GetTile(pos);
        return tile.WorldPosition(tileSize, heightStep) + Vector3.up * heightStep * 3f;
    }

    public void SetOccupant(Vector2Int pos, Unit unit)
    {
        if(tiles.TryGetValue(pos, out var tile))
        {
            tile.occupant = unit;
        }
    }

    public void ClearOccupant(Vector2Int pos)
    {
        if(tiles.TryGetValue(pos, out var tile))
        {
            tile.occupant = null;
        }
    }

    public IEnumerable<Tile> AllTiles() => tiles.Values;

    public List<Tile> GetWalkableTilesInZone(int xMin, int xMax, int zMin, int zMax)
    {
        var result = new List<Tile>();
        for (int x = xMin; x <= xMax; x++)
            for (int z = zMin; z <= zMax; z++)
                if (tiles.TryGetValue(new Vector2Int(x, z), out var tile) && tile.isWalkable && tile.occupant == null)
                {
                    result.Add(tile);
                }
        return result;
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
    }

    public void GenerateGrid()
    {
        tiles.Clear();
        float offsetX = noiseSeed * 100f;
        float offsetZ = noiseSeed * 100f;
        const float kMin = 0.10f;
        const float kMax = 0.90f;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                float raw = Mathf.PerlinNoise((x + offsetX) * biome.noiseScale, (z + offsetZ) * biome.noiseScale);
                float sample = Mathf.Clamp01(Mathf.InverseLerp(kMin, kMax, raw));
                sample = Mathf.Clamp01(sample + ApplyFocalBias(x, z) * biome.focalSlopeStrength);

                int height = Mathf.RoundToInt(Mathf.Lerp(biome.minHeight, biome.maxHeight, sample));
                TileType type = biome.Classify(sample, out bool walkable);
                Vector2Int pos = new Vector2Int(x, z);
                tiles[pos] = new Tile(pos, height, type, walkable);
            }
        }

        if (biome.useFocalPoint)
            ApplySlopeLimiting();

        LevelWaterBodies();
    }

    void LevelWaterBodies()
    {
        var visited = new HashSet<Vector2Int>();
        var offsets = new[] { new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1) };

        foreach (var kvp in tiles)
        {
            if (kvp.Value.type != TileType.Water || visited.Contains(kvp.Key))
            {
                continue;
            }

            var body = new List<Tile>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(kvp.Key);
            visited.Add(kvp.Key);

            while (queue.Count > 0)
            {
                var pos = queue.Dequeue();
                body.Add(tiles[pos]);
                foreach (var offset in offsets)
                {
                    var next = pos + offset;
                    if (!visited.Contains(next)
                        && tiles.TryGetValue(next, out var n)
                        && n.type == TileType.Water)
                    {
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            int minH = int.MaxValue;
            foreach (var t in body) minH = Mathf.Min(minH, t.height);
            foreach (var t in body) t.height = minH;
        }
    }

    float ApplyFocalBias(int x, int z)
    {
        if (!biome.useFocalPoint) return 0f;
        Vector2 normalizedPos = new Vector2((float)x / (width - 1), (float)z / (depth - 1));
        float dist = Vector2.Distance(normalizedPos, biome.focalPoint);
        float maxDist = Mathf.Max(
            Vector2.Distance(biome.focalPoint, new Vector2(0, 0)),
            Vector2.Distance(biome.focalPoint, new Vector2(1, 0)),
            Vector2.Distance(biome.focalPoint, new Vector2(0, 1)),
            Vector2.Distance(biome.focalPoint, new Vector2(1, 1))
        );
        float t = dist / maxDist;
        return biome.riseTowardFocal ? (1f - t) : t;
    }

    void ApplySlopeLimiting()
    {
        Vector2Int[] offsets = { new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1) };

        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var kvp in tiles)
            {
                Tile tile = kvp.Value;
                foreach (var offset in offsets)
                {
                    if (tiles.TryGetValue(kvp.Key + offset, out Tile neighbor) && tile.height > neighbor.height + 1)
                    {
                        tile.height = neighbor.height + 1;
                        changed = true;
                    }
                }
            }
        }

        float heightRange = biome.maxHeight - biome.minHeight;
        foreach (Tile tile in tiles.Values)
        {
            float t = heightRange > 0 ? (float)(tile.height - biome.minHeight) / heightRange : 0f;
            tile.type = biome.Classify(t, out bool walkable);
            tile.isWalkable = walkable;
        }
    }
}
