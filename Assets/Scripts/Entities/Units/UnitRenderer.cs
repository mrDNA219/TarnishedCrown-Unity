using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UnitRenderer : MonoBehaviour
{
    private Dictionary<Unit, GameObject> unitGameObjects = new();

    [Header("References")]
    public MapGrid grid;
    public GameObject unitParent;

    [Header("Animation")]
    public float stepDuration = 0.2f;

    void Start() => RenderUnits();

    public void MoveUnit(Unit unit, Vector3 worldPos)
    {
        if (unitGameObjects.TryGetValue(unit, out var go))
            go.transform.position = worldPos;
    }

    public IEnumerator AnimateMove(Unit unit, List<Vector2Int> path)
    {
        if (!unitGameObjects.TryGetValue(unit, out var gameObject)) yield break;

        for (int i = 1; i < path.Count; i++)
        {
            Vector3 from = TileWorldPos(grid.GetTile(path[i - 1]));
            Vector3 to = TileWorldPos(grid.GetTile(path[i]));

            float elapsed = 0f;
            while (elapsed < stepDuration)
            {
                elapsed += Time.deltaTime;
                gameObject.transform.position = Vector3.Lerp(from, to, elapsed / stepDuration);
                yield return null;
            }
            gameObject.transform.position = to;
        }
    }

    public Renderer GetRenderer(Unit unit)
    {
        if (unitGameObjects.TryGetValue(unit, out var go))
            return go.GetComponentInChildren<Renderer>();
        return null;
    }

    public GameObject GetUnitGameObject(Unit unit)
    {
        unitGameObjects.TryGetValue(unit, out var go);
        return go;
    }

    public void RemoveUnit(Unit unit)
    {
        if (unitGameObjects.TryGetValue(unit, out var gameObject))
        {
            Destroy(gameObject);
            unitGameObjects.Remove(unit);
        }
    }

    Vector3 TileWorldPos(Tile tile)
    {
        Vector3 pos = tile.WorldPosition(grid.tileSize, grid.heightStep);
        pos.y += grid.heightStep * 2;
        return pos;
    }

    void RenderUnits()
    {
        foreach (Tile tile in grid.AllTiles())
        {
            if (tile.occupant == null) continue;
            Vector3 pos = tile.WorldPosition(grid.tileSize, grid.heightStep);
            pos = new Vector3(pos.x, pos.y + (grid.heightStep * 2), pos.z);
            GameObject newUnit = Instantiate(tile.occupant.data.prefab, pos, Quaternion.identity, unitParent.transform);
            newUnit.AddComponent<UnitMarker>().Initialize(tile.occupant);
            newUnit.GetComponentInChildren<StatusBar>().Initialize(tile.occupant);
            unitGameObjects[tile.occupant] = newUnit;
        }
    }
}
