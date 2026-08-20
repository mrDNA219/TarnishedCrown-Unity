using UnityEngine;

[CreateAssetMenu(fileName = "NewBiomePool", menuName = "Tactics/Biome Pool")]
public class BiomePool : ScriptableObject
{
    public BiomeData[] biomes;

    [Header("Encounter Budget")]
    public int minBudget = 8;
    public int maxBudget = 12;

    public BiomeData PickRandom()
    {
        if (biomes == null || biomes.Length == 0) return null;
        return biomes[Random.Range(0, biomes.Length)];
    }

    public int RollBudget() => Random.Range(minBudget, maxBudget + 1);
}
