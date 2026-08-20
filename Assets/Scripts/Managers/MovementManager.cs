using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovementManager : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public UnitRenderer unitRenderer;
    public SelectionManager selectionManager;
    public BattleStateManager stateManager;
    public TurnManager turnManager;
    public TileHighlighter highlighter;
    public TileStatusEffectManager tileStatusEffectManager;

    Dictionary<Vector2Int, int> _reachableTiles = new();
    bool _isActive;

    void OnEnable()
    {
        selectionManager.OnTileSelected += HandleTileSelection;
        stateManager.OnStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        selectionManager.OnTileSelected -= HandleTileSelection;
        stateManager.OnStateChanged -= HandleStateChanged;
    }

    public void EnterMovementMode()
    {
        Unit unit = stateManager.ActiveUnit;
        if (unit == null) return;
        if (turnManager != null && (unit.actionPoints <= 0 || unit.hasMovedThisTurn)) return;

        _reachableTiles = Pathfinder.GetReachableTiles(grid, unit.gridPosition, unit.moveRange, unit.type, tileStatusEffectManager?.database);
        highlighter.ShowReachable(_reachableTiles.Keys);
        _isActive = true;
        stateManager.TransitionTo(BattleState.MovementMode);
    }

    public void TeleportUnit(Unit unit, Vector2Int destination)
    {
        grid.ClearOccupant(unit.gridPosition);
        grid.SetOccupant(destination, unit);
        unit.gridPosition = destination;
        tileStatusEffectManager?.RefreshUnitModifiers(unit);

        Tile tile = grid.GetTile(destination);
        Vector3 worldPos = tile.WorldPosition(grid.tileSize, grid.heightStep);
        worldPos.y += grid.heightStep * 2;
        unitRenderer.MoveUnit(unit, worldPos);
    }

    public IEnumerator ExecuteMove(Unit unit, Vector2Int destination)
    {
        List<Vector2Int> path = Pathfinder.FindPath(grid, unit.gridPosition, destination, unit.type, tileStatusEffectManager?.database);

        grid.ClearOccupant(unit.gridPosition);
        grid.SetOccupant(destination, unit);
        unit.gridPosition = destination;
        unit.actionPoints--;
        unit.hasMovedThisTurn = true;
        tileStatusEffectManager?.RefreshUnitModifiers(unit);

        if (path != null) yield return StartCoroutine(unitRenderer.AnimateMove(unit, path));
        else
        {
            Tile tile = grid.GetTile(destination);
            Vector3 worldPos = tile.WorldPosition(grid.tileSize, grid.heightStep);
            worldPos.y += grid.heightStep * 2;
            unitRenderer.MoveUnit(unit, worldPos);
        }
    }

    void HandleTileSelection(Vector2Int position, Unit occupant)
    {
        if (stateManager.CurrentState != BattleState.MovementMode) return;
        if (!_reachableTiles.ContainsKey(position)) return;

        Tile destination = grid.GetTile(position);
        if (destination == null || !destination.isWalkable || destination.occupant != null) return;

        Unit unit = stateManager.ActiveUnit;
        _isActive = false;
        highlighter.ClearHighlights();
        _reachableTiles.Clear();

        StartCoroutine(PlayerMove(unit, position));
    }

    IEnumerator PlayerMove(Unit unit, Vector2Int destination)
    {
        yield return StartCoroutine(ExecuteMove(unit, destination));
        stateManager.TransitionTo(BattleState.UnitSelected);
    }

    void HandleStateChanged(BattleState state)
    {
        if (_isActive && state != BattleState.MovementMode)
        {
            _isActive = false;
            highlighter.ClearHighlights();
            _reachableTiles.Clear();
        }
    }
}
