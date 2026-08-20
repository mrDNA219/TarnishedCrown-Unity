using UnityEngine;

public class CampSetup : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public CampUnitLoader unitLoader;
    public BiomePool biomePool;
    public ClutterRenderer clutterRenderer;
    public EnvironmentManager environmentManager;
    public BattleStateManager stateManager;

    [Header("Grid size")]
    public int gridWidth = 9;
    public int gridDepth = 9;

    void Awake()
    {
        if (biomePool != null)
            grid.biome = biomePool.PickRandom();

        grid.noiseSeed = Random.Range(0, 100000);
        grid.width = gridWidth;
        grid.depth = gridDepth;
        grid.GenerateGrid();
        clutterRenderer.BuildClutter();
        environmentManager.Apply(grid.biome.environmentProfile);

        unitLoader.Load();

        GameSession.Data.currentSceneId = "CampScene";

        GameSession.GetOrCreateHero("Tarnished").somaticPoints = 5;
        GameSession.GetOrCreateHero("Warrior").somaticPoints = 5;
        GameSession.GetOrCreateHero("Magician").somaticPoints = 5;
        GameSession.GetOrCreateHero("Lover").somaticPoints = 5;
        SeedMediumOnce("1"); //Celestial Acid (Magician)
        SeedMediumOnce("2"); //Ursine Scar (Warrior)
        SeedMediumOnce("3"); //Orpiment Gold (Tarnished)
        SeedMediumOnce("4"); //Rubedo Extract (Lover)
    }

    static void SeedMediumOnce(string mediumId)
    {
        if (GameSession.Data.mediumInventory.Exists(e => e.itemId == mediumId)) return;
        GameSession.AddMediumToInventory(mediumId);
    }

    void Start()
    {
        stateManager.TransitionTo(BattleState.UnitSelected, unitLoader.Tarnished);
    }
}
