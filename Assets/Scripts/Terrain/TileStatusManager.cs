using System;
using UnityEngine;

[Serializable]
public struct TileStatusVisual
{
    public TileStatusType status;
    public Material material;
}

public class TileStatusManager : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public MapRenderer mapRenderer;

    [Header("Status Visuals")]
    public TileStatusVisual[] statusVisuals;

    [Header("Synergy")]
    public TileStatusSynergyDatabase synergyDatabase;

    public event Action OnRoundTick;
    public event Action<Vector2Int> OnStatusChanged;

    public event Action<Vector2Int, TileStatusSynergyData> OnStatusSynergyTriggered;

    Material MaterialFor(TileStatusType status)
    {
        foreach (TileStatusVisual visual in statusVisuals)
            if (visual.status == status) return visual.material;
        return null;
    }

    public TileStatusType GetStatus(Vector2Int pos) => grid.GetTile(pos)?.status ?? TileStatusType.None;

    public void ApplyStatus(Vector2Int pos, TileStatusType status, int turnsRemaining)
    {
        Tile tile = grid.GetTile(pos);
        if (tile == null) return;

        TileStatusType previous = tile.status;
        TileStatusSynergyData synergy = previous != TileStatusType.None && previous != status
            ? synergyDatabase?.GetSynergy(previous, status)
            : null;

        if (synergy != null)
        {
            ClearStatus(pos);
            OnStatusSynergyTriggered?.Invoke(pos, synergy);
            return;
        }

        tile.status = status;
        tile.statusTurnsRemaining = turnsRemaining;

        TileMarker marker = mapRenderer.GetMarker(pos);
        Material overrideMaterial = MaterialFor(status);
        if (marker != null && overrideMaterial != null)
            marker.ApplyStatusMaterial(overrideMaterial);

        OnStatusChanged?.Invoke(pos);
    }

    public void ClearStatus(Vector2Int pos)
    {
        Tile tile = grid.GetTile(pos);
        if (tile == null || tile.status == TileStatusType.None) return;

        tile.status = TileStatusType.None;
        tile.statusTurnsRemaining = 0;

        TileMarker marker = mapRenderer.GetMarker(pos);
        if (marker != null)
            marker.ClearStatusMaterial();

        OnStatusChanged?.Invoke(pos);
    }

    public void TickStatuses()
    {
        foreach (Tile tile in grid.AllTiles())
        {
            if (tile.status == TileStatusType.None || tile.statusTurnsRemaining < 0) continue;

            tile.statusTurnsRemaining--;
            if (tile.statusTurnsRemaining <= 0)
                ClearStatus(tile.gridPosition);
        }

        OnRoundTick?.Invoke();
    }

    [ContextMenu("DEBUG: Bless Active Unit's Tile")]
    void DebugBlessActiveUnitTile()
    {
        Unit active = BattleStateManager.Instance?.ActiveUnit;
        if (active == null) return;
        ApplyStatus(active.gridPosition, TileStatusType.Blessed, -1);
    }

    [ContextMenu("DEBUG: Curse Active Unit's Tile")]
    void DebugCurseActiveUnitTile()
    {
        Unit active = BattleStateManager.Instance?.ActiveUnit;
        if (active == null) return;
        ApplyStatus(active.gridPosition, TileStatusType.Cursed, -1);
    }

    [ContextMenu("DEBUG: Clear Active Unit's Tile")]
    void DebugClearActiveUnitTile()
    {
        Unit active = BattleStateManager.Instance?.ActiveUnit;
        if (active == null) return;
        ClearStatus(active.gridPosition);
    }
}
