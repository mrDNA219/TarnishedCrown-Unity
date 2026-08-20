using System.Collections.Generic;
using UnityEngine;

public class MapRenderer : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;

    readonly Dictionary<Vector2Int, TileMarker> _markerRegistry = new();

    public TileMarker GetMarker(Vector2Int pos) =>
        _markerRegistry.TryGetValue(pos, out var m) ? m : null;

    [SerializeField] GameObject terrainParent;

    void Start()
    {
        RenderMap();
    }

    public void RenderMap()
    {
        Shader.SetGlobalFloat("_HeightWorldMin", grid.minHeight * grid.heightStep);
        Shader.SetGlobalFloat("_HeightWorldMax", grid.maxHeight * grid.heightStep);
        _markerRegistry.Clear();
        foreach (Transform tform in terrainParent.transform)
        {
            Destroy(tform.gameObject);
        }

        foreach (Tile tile in grid.AllTiles())
        {
            GameObject prefab = grid.biome.PrefabFor(tile.type);
            if (prefab == null) continue;
            Vector3 worldPosition = tile.WorldPosition(grid.tileSize, grid.heightStep);
            GameObject newTile = Instantiate(prefab, worldPosition, Quaternion.identity, terrainParent.transform);
            var rend = newTile.GetComponent<Renderer>();
            Material mat = grid.biome.MaterialFor(tile.type);
            if (rend != null)
            {
                rend.material = mat;
                if (rend.material.HasProperty("_BaseColor"))
                {
                    Color.RGBToHSV(rend.material.GetColor("_BaseColor"), out float h, out float s, out float v);
                    v = Mathf.Clamp01(v + Random.Range(-0.16f, 0.16f));
                    s = Mathf.Clamp01(s + Random.Range(-0.08f, 0.08f));
                    rend.material.SetColor("_BaseColor", Color.HSVToRGB(h, s, v));
                }
                if (rend.material.HasProperty("_ClumpVariation"))
                    rend.material.SetFloat("_ClumpVariation", Random.Range(0.15f, 1f));
            }
            var marker = newTile.AddComponent<TileMarker>();
            marker.Initialize(tile);
            _markerRegistry[tile.gridPosition] = marker;
        }
    }
}
