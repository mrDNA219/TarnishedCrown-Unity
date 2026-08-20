using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class UnitLoader : MonoBehaviour
{
    private List<Unit> _unitList = new();
    private List<Unit> _enemyList = new();
    private List<Unit> _playerList = new();

    [Header("References")]
    public MapGrid grid;
    [FormerlySerializedAs("gemDatabase")] public MediumDatabase mediumDatabase;

    [Header("Unit Templates")]
    public UnitData[] playerUnits;
    public UnitData[] enemyUnits;

    public void Load()
    {
        PopulateUnitList();
        AttachUnitsToGrid();
    }

    public IEnumerable<Unit> AllUnits() => _unitList;

    void PopulateUnitList()
    {
        foreach (UnitData data in playerUnits)
        {
            HeroSaveEntry save = GameSession.GetOrCreateHero(data.unitName);
            List<MediumData> mediums = GameSession.ResolveSocketedMediums(data.unitName, mediumDatabase);
            Unit unit = new Unit(data, Vector2Int.zero, save.level, save.currentXp, mediums);
            _unitList.Add(unit);
            _playerList.Add(unit);
        }
        foreach (UnitData data in enemyUnits)
        {
            Unit unit = new Unit(data, Vector2Int.zero);
            _unitList.Add(unit);
            _enemyList.Add(unit);
        }
    }

    void AttachUnitsToGrid()
    {
        int halfX = grid.width / 2;
        int halfZ = grid.depth / 2;

        List<Tile> enemyZone = grid.GetWalkableTilesInZone(halfX, grid.width - 1, halfZ, grid.depth - 1);
        enemyZone.Reverse();

        PlaceGroup(_playerList, grid.GetWalkableTilesInZone(0, halfX - 1, 0, halfZ - 1));
        PlaceGroup(_enemyList, enemyZone);
    }

    void PlaceGroup(List<Unit> units, List<Tile> zone)
    {
        if (units.Count > zone.Count) 
        {
            Debug.LogWarning($"Only {zone.Count} walkable tiles available for {units.Count} units — some won't spawn!!");
        }

        for (int i = 0; i < units.Count && i < zone.Count; i++)
        {
            units[i].gridPosition = zone[i].gridPosition;
            grid.SetOccupant(zone[i].gridPosition, units[i]);
        }
    }
}
