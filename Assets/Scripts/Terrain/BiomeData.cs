using UnityEngine;

[System.Serializable]
public struct BiomeTileRule
{
    public float maxNormalizedHeight;
    public TileType tileType;
    public bool isWalkable;
}

[System.Serializable]
public struct BiomeTileVisuals
{
    public TileType tileType;
    public GameObject prefab;
    public Material material;
}

[CreateAssetMenu(fileName = "BiomeData", menuName = "Tactics/Biome Data")]
public class BiomeData : ScriptableObject
{
    [Header("Height Generation")]
    public int minHeight = 0;
    public int maxHeight = 4;
    public float heightStep = 0.5f;
    public float noiseScale = 0.3f;

    [Header("Focal Point Elevation")]
    public bool useFocalPoint = false;
    [Tooltip("Normalized grid position (0,0) = bottom-left, (1,1) = top-right")]
    public Vector2 focalPoint = new Vector2(0.5f, 0.5f);
    [Range(0f, 1f)]
    public float focalSlopeStrength = 0.5f;
    [Tooltip("True = elevation rises toward focal point (mountain). False = rises away (crater/depression).")]
    public bool riseTowardFocal = true;

    [Header("Tile Classification")]
    public BiomeTileRule[] tileRules;

    [Header("Tile Visuals")]
    public BiomeTileVisuals[] tileVisuals;

    [Header("Environment")]
    public EnvironmentProfile environmentProfile;

    public TileType Classify(float normalizedHeight, out bool isWalkable)
    {
        if (tileRules != null)
        {
            for (int i = 0; i < tileRules.Length; i++)
            {
                if (normalizedHeight <= tileRules[i].maxNormalizedHeight)
                {
                    isWalkable = tileRules[i].isWalkable;
                    return tileRules[i].tileType;
                }
            }
            var last = tileRules[tileRules.Length - 1];
            isWalkable = last.isWalkable;
            return last.tileType;
        }
        isWalkable = true;
        return TileType.Grass;
    }

    public GameObject PrefabFor(TileType type)
    {
        if (tileVisuals != null)
            foreach (var v in tileVisuals)
                if (v.tileType == type) return v.prefab;
        return null;
    }

    public Material MaterialFor(TileType type)
    {
        if (tileVisuals != null)
            foreach (var v in tileVisuals)
                if (v.tileType == type) return v.material;
        return null;
    }
}
