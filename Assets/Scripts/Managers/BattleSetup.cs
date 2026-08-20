using UnityEngine;

public class BattleSetup : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public UnitLoader unitLoader;
    public EnemyPool enemyPool;
    public BiomePool biomePool;
    public ClutterRenderer clutterRenderer;
    public EnvironmentManager environmentManager;

    public int EncounterBudget { get; private set; } = 10;

    void Awake()
    {
        if (biomePool != null)
        {
            grid.biome = biomePool.PickRandom();
            EncounterBudget = biomePool.RollBudget();
        }
        grid.noiseSeed = Random.Range(0, 100000);
        grid.width = Random.Range(12, 17);
        grid.depth = Random.Range(12, 17);
        grid.GenerateGrid();
        clutterRenderer.BuildClutter();
        environmentManager.Apply(grid.biome.environmentProfile);
        unitLoader.enemyUnits = EncounterGenerator.Generate(enemyPool, EncounterBudget);
        unitLoader.Load();
    }
}
