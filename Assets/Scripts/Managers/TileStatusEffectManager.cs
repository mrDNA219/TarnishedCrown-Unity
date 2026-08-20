using UnityEngine;

public class TileStatusEffectManager : MonoBehaviour
{
    [Header("References")]
    public TileStatusEffectDatabase database;
    public TileStatusManager tileStatusManager;
    public MapGrid grid;
    public CombatManager combatManager;

    void OnEnable()
    {
        tileStatusManager.OnRoundTick += ResolveRoundEffects;
        tileStatusManager.OnStatusChanged += HandleStatusChanged;
        tileStatusManager.OnStatusSynergyTriggered += HandleSynergyTriggered;
    }

    void OnDisable()
    {
        tileStatusManager.OnRoundTick -= ResolveRoundEffects;
        tileStatusManager.OnStatusChanged -= HandleStatusChanged;
        tileStatusManager.OnStatusSynergyTriggered -= HandleSynergyTriggered;
    }

    void HandleStatusChanged(Vector2Int pos) => RefreshUnitModifiers(grid.GetTile(pos)?.occupant);

    void HandleSynergyTriggered(Vector2Int pos, TileStatusSynergyData synergy)
    {
        Unit occupant = grid.GetTile(pos)?.occupant;
        if (occupant == null || !occupant.isAlive || synergy.amount <= 0) return;
        if (synergy.isHeal && occupant.type != UnitType.Player) return;

        if (synergy.isHeal)
            combatManager.ApplyHeal(null, occupant, synergy.amount);
        else
            combatManager.ApplyEnvironmentalDamage(occupant, synergy.amount);
    }

    void ResolveRoundEffects()
    {
        foreach (Tile tile in grid.AllTiles())
        {
            Unit occupant = tile.occupant;
            if (occupant == null || !occupant.isAlive) continue;

            TileStatusEffectData effect = database?.GetByStatus(tile.status);
            if (effect == null || effect.hpPerRound == 0 || !effect.AppliesTo(occupant.type)) continue;

            if (effect.hpPerRound < 0)
                combatManager.ApplyEnvironmentalDamage(occupant, -effect.hpPerRound);
            else
                combatManager.ApplyHeal(null, occupant, effect.hpPerRound);
        }
    }

    public void RefreshUnitModifiers(Unit unit)
    {
        if (unit == null) return;
        TileStatusEffectData effect = GetActiveEffectFor(unit);
        unit.SetTileStatusModifiers(effect?.statModifiers);
    }

    public TileStatusEffectData GetActiveEffectFor(Unit unit)
    {
        if (unit == null) return null;

        Tile tile = grid.GetTile(unit.gridPosition);
        TileStatusEffectData effect = tile != null ? database?.GetByStatus(tile.status) : null;
        return effect != null && effect.AppliesTo(unit.type) ? effect : null;
    }
}
