using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class CampUnitLoader : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    [FormerlySerializedAs("gemDatabase")] public MediumDatabase mediumDatabase;

    [Header("Tarnished (controllable)")]
    public UnitData tarnishedData;
    public Vector2Int tarnishedSpawn;

    [Header("Standees (fixed, non-controllable)")]
    public UnitData[] standeeData;
    public Vector2Int[] standeeSpawns;

    public Unit Tarnished { get; private set; }
    public List<Unit> Standees { get; } = new();

    public void Load()
    {
        Tarnished = BuildUnit(tarnishedData, tarnishedSpawn);

        for (int i = 0; i < standeeData.Length && i < standeeSpawns.Length; i++)
            Standees.Add(BuildUnit(standeeData[i], standeeSpawns[i]));
    }

    Unit BuildUnit(UnitData data, Vector2Int spawn)
    {
        HeroSaveEntry save = GameSession.GetOrCreateHero(data.unitName);
        List<MediumData> mediums = GameSession.ResolveSocketedMediums(data.unitName, mediumDatabase);
        Unit unit = new Unit(data, spawn, save.level, save.currentXp, mediums);
        grid.SetOccupant(spawn, unit);
        return unit;
    }
}
