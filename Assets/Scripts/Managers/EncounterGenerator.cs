using System.Collections.Generic;
using UnityEngine;

public static class EncounterGenerator
{
    public static UnitData[] Generate(EnemyPool pool, int budget)
    {
        List<UnitData> result = new();
        int remaining = budget;

        List<UnitData> affordable = Affordable(pool.enemies, remaining);
        while (affordable.Count > 0)
        {
            UnitData pick = affordable[Random.Range(0, affordable.Count)];
            result.Add(pick);
            remaining -= pick.threatValue;
            affordable = Affordable(pool.enemies, remaining);
        }

        return result.ToArray();
    }

    static List<UnitData> Affordable(UnitData[] pool, int remaining)
    {
        List<UnitData> result = new();
        foreach (UnitData unit in pool)
            if (unit.threatValue > 0 && unit.threatValue <= remaining)
            {
                result.Add(unit);
            }
        return result;
    }
}
