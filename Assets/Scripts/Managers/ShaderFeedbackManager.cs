using UnityEngine;

public class ShaderFeedbackManager : MonoBehaviour
{
    static readonly int SelectionIntensity = Shader.PropertyToID("_SelectionIntensity");
    static readonly int HeightAdvantageIntensity = Shader.PropertyToID("_HeightAdvantageIntensity");

    [Header("References")]
    public BattleStateManager stateManager;
    public UnitRenderer unitRenderer;
    public MapGrid grid;

    Unit _activeUnit;

    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HandleStateChanged(BattleState state)
    {
        ClearUnit(_activeUnit);
        _activeUnit = state == BattleState.BattleIdle ? null : stateManager.ActiveUnit;

        switch (state)
        {
            case BattleState.UnitSelected:
            case BattleState.MovementMode:
            case BattleState.InstinctiveMode:
                SetFloat(_activeUnit, SelectionIntensity, 1f);
                break;

            case BattleState.TargetingMode:
                SetFloat(_activeUnit, SelectionIntensity, 1f);
                if (HasHeightAdvantage(_activeUnit))
                    SetFloat(_activeUnit, HeightAdvantageIntensity, 1f);
                break;
        }
    }

    void ClearUnit(Unit unit)
    {
        SetFloat(unit, SelectionIntensity, 0f);
        SetFloat(unit, HeightAdvantageIntensity, 0f);
    }

    void SetFloat(Unit unit, int propertyId, float value)
    {
        if (unit == null) return;
        Renderer rend = unitRenderer.GetRenderer(unit);
        if (rend != null) rend.material.SetFloat(propertyId, value);
    }

    bool HasHeightAdvantage(Unit unit)
    {
        if (unit == null) return false;
        Tile attackerTile = grid.GetTile(unit.gridPosition);
        if (attackerTile == null) return false;

        int range = unit.data.weapon?.range ?? 1;
        for (int dx = -range; dx <= range; dx++)
        {
            for (int dz = -range; dz <= range; dz++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dz) > range || (dx == 0 && dz == 0)) continue;
                Tile target = grid.GetTile(unit.gridPosition + new Vector2Int(dx, dz));
                if (target?.occupant != null && target.occupant.type != unit.type)
                {
                    if (attackerTile.height > target.height) return true;
                }
            }
        }
        return false;
    }
}
