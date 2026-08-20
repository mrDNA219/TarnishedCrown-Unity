using UnityEngine;

[System.Serializable]
public struct SkySettings
{
    [ColorUsage(true, true)] public Color zenithColor;
    [ColorUsage(true, true)] public Color horizonColor;
    [ColorUsage(true, true)] public Color nadirColor;
}

[System.Serializable]
public struct CloudSettings
{
    public bool enabled;
    [ColorUsage(true, true)] public Color color;
    [Range(0f, 5f)] public float densityMultiplier;
    [Range(0f, 1f)] public float densityThreshold;
    [Range(0f, 5f)] public float absorption;
    [Range(0.001f, 0.5f)] public float noiseScale;
    [Range(0f, 2f)] public float noiseSpeed;
    public Vector2 windDir;
    [Range(4, 64)] public int stepCount;
    public float minY;
    public float maxY;
    public int edgePadding;
}

[System.Serializable]
public struct SnowDriftSettings
{
    public bool enabled;
    public Color color;
    [Range(0f, 5f)] public float riseSpeed;
    [Range(0.5f, 8f)] public float density;
    [Range(0.02f, 0.4f)] public float particleSize;
    [Range(0f, 1f)] public float driftStrength;
    [Range(0f, 4f)] public float brightness;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct DustMoteSettings
{
    public bool enabled;
    [ColorUsage(true, true)] public Color color;
    [Range(0f, 3f)] public float riseSpeed;
    [Range(0.5f, 8f)] public float density;
    [Range(0.02f, 0.3f)] public float particleRadius;
    [Range(0f, 5f)] public float pulseSpeed;
    [Range(0f, 4f)] public float brightness;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct HeatSettings
{
    public bool enabled;
    [Range(0f, 0.05f)] public float distortionStrength;
    [Range(0f, 5f)] public float scrollSpeed;
    [Range(0.1f, 5f)] public float noiseScale;
    [Tooltip("Extension above tile top face surface")]
    public float quadHeight;
    [Tooltip("World units above the tile center where distortion begins")]
    public float surfaceOffset;
    [Tooltip("Tile types that emit heat distortion")]
    public TileType[] affectedTileTypes;
    [Tooltip("A tile carrying one of these statuses is excluded even if its TileType matches " +
        "affectedTileTypes Freeze/Douse override Molten's material to a transparent-queue " +
        "shader, which drops it out of _CameraOpaqueTexture and breaks this effect's refraction.")]
    public TileStatusType[] suppressingStatuses;
}

[System.Serializable]
public struct SnowFallSettings
{
    public bool enabled;
    public Color primaryColor;
    public Color secondaryColor;
    [Range(0f, 3f)] public float fallSpeed;
    [Range(0.5f, 8f)] public float primaryDensity;
    [Range(0.02f, 0.4f)] public float primarySize;
    [Range(0.5f, 8f)] public float secondaryDensity;
    [Range(0.02f, 0.4f)] public float secondarySize;
    [Range(0f, 1f)] public float driftStrength;
    [Range(0f, 4f)] public float brightness;
    public Vector2 leanDirection;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct RainSettings
{
    public bool enabled;
    public Color primaryColor;
    public Color secondaryColor;
    [Range(0f, 5f)] public float fallSpeed;
    [Range(0.5f, 8f)] public float primaryDensity;
    [Range(0.01f, 0.2f)] public float primarySize;
    [Range(0.5f, 10f)] public float secondaryDensity;
    [Range(0.01f, 0.15f)] public float secondarySize;
    [Range(0f, 0.5f)] public float driftStrength;
    [Range(0f, 4f)] public float brightness;
    public Vector2 leanDirection;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct GroundFogSettings
{
    public bool enabled;
    [ColorUsage(true, true)] public Color fogColor;
    [Range(0f, 5f)] public float densityMultiplier;
    [Range(0f, 1f)] public float patchiness;
    [Range(0.01f, 0.5f)] public float noiseScale;
    [Range(0f, 2f)] public float windSpeed;
    public Vector2 windDir;
    [Range(4, 32)] public int stepCount;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct AshFallSettings
{
    public bool enabled;
    public Color ashColor;
    [ColorUsage(true, true)] public Color emberColor;
    [Range(0f, 3f)] public float fallSpeed;
    [Range(0.5f, 8f)] public float ashDensity;
    [Range(0.02f, 0.3f)] public float ashSize;
    [Range(0.3f, 4f)] public float emberDensity;
    [Range(0.05f, 0.4f)] public float emberSize;
    [Range(0f, 1f)] public float driftStrength;
    [Range(0f, 5f)] public float pulseSpeed;
    [Range(0f, 4f)] public float brightness;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct FrostBreathSettings
{
    public bool enabled;
    public Color color;
    [Range(0f, 2f)] public float riseSpeed;
    [Range(0.5f, 6f)] public float density;
    [Range(0.05f, 0.6f)] public float wispSize;
    [Range(0f, 3f)] public float swaySpeed;
    [Range(0f, 2f)] public float opacity;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[System.Serializable]
public struct LightShaftSettings
{
    public bool enabled;
    [ColorUsage(true, true)] public Color color;
    [Range(0.5f, 6f)] public float density;
    [Range(0.02f, 0.4f)] public float shaftRadius;
    [Range(0f, 2f)] public float swaySpeed;
    [Range(0f, 0.15f)] public float swayAmount;
    [Range(0f, 4f)] public float brightness;
    public Vector2 shaftLean;
    public float quadHeight;
    public float surfaceOffset;
    public TileType[] affectedTileTypes;
}

[CreateAssetMenu(fileName = "EnvironmentProfile", menuName = "Tactics/Environment Profile")]
public class EnvironmentProfile : ScriptableObject
{
    [Header("Sky")]
    public SkySettings sky = new SkySettings
    {
        zenithColor = new Color(0.1f, 0.3f, 0.7f, 1f),
        horizonColor = new Color(0.6f, 0.75f, 0.9f, 1f),
        nadirColor = new Color(0.25f, 0.25f, 0.3f, 1f),
    };

    [Header("Snow Drift")]
    public SnowDriftSettings snowDrift = new SnowDriftSettings
    {
        enabled = false,
        color = new Color(0.9f, 0.95f, 1.0f, 1.0f),
        riseSpeed = 1.2f,
        density = 4.0f,
        particleSize = 0.12f,
        driftStrength = 0.6f,
        brightness = 2.0f,
        quadHeight = 3.0f,
        surfaceOffset = 0.5f,
        affectedTileTypes = new TileType[] { TileType.Ice, TileType.Snow },
    };

    [Header("Dust Motes")]
    public DustMoteSettings dustMotes = new DustMoteSettings
    {
        enabled = false,
        color = new Color(0.8f, 1.0f, 0.3f, 1.0f),
        riseSpeed = 0.4f,
        density = 3.0f,
        particleRadius = 0.08f,
        pulseSpeed = 1.2f,
        brightness = 1.5f,
        quadHeight = 3.0f,
        surfaceOffset = 0.5f,
        affectedTileTypes = new TileType[] { TileType.Grass, TileType.TallGrass },
    };

    [Header("Heat Distortion")]
    public HeatSettings heat = new HeatSettings
    {
        enabled = false,
        distortionStrength = 0.012f,
        scrollSpeed = 1.5f,
        noiseScale = 1.2f,
        quadHeight = 2.0f,
        surfaceOffset = 0.5f,
        affectedTileTypes = new TileType[] { TileType.Molten },
        suppressingStatuses = new TileStatusType[] { TileStatusType.Freeze, TileStatusType.Douse },
    };

    [Header("Snow Fall")]
    public SnowFallSettings snowFall = new SnowFallSettings
    {
        enabled = false,
        primaryColor = new Color(0.95f, 0.97f, 1.0f, 0.9f),
        secondaryColor = new Color(0.8f, 0.88f, 1.0f, 0.6f),
        fallSpeed = 0.7f,
        primaryDensity = 2.5f,
        primarySize = 0.15f,
        secondaryDensity = 5.0f,
        secondarySize = 0.06f,
        driftStrength = 0.35f,
        brightness = 1.2f,
        leanDirection = Vector2.zero,
        quadHeight = 5.0f,
        surfaceOffset = 0.5f,
        affectedTileTypes = new TileType[] { TileType.Snow, TileType.Ice },
    };

    [Header("Rain")]
    public RainSettings rain = new RainSettings
    {
        enabled = false,
        primaryColor = new Color(0.65f, 0.72f, 0.82f, 0.85f),
        secondaryColor = new Color(0.7f, 0.78f, 0.88f, 0.45f),
        fallSpeed = 2.8f,
        primaryDensity = 3.5f,
        primarySize = 0.04f,
        secondaryDensity = 6.0f,
        secondarySize = 0.025f,
        driftStrength = 0.08f,
        brightness = 1.0f,
        leanDirection = Vector2.zero,
        quadHeight = 5.0f,
        surfaceOffset = 0.5f,
        affectedTileTypes = new TileType[] { TileType.Grass, TileType.TallGrass },
    };

    [Header("Ground Fog")]
    public GroundFogSettings groundFog = new GroundFogSettings
    {
        enabled = false,
        fogColor = new Color(0.85f, 0.9f, 1.0f, 1.0f),
        densityMultiplier = 1.5f,
        patchiness = 0.35f,
        noiseScale = 0.15f,
        windSpeed = 0.08f,
        windDir = Vector2.right,
        stepCount = 16,
        quadHeight = 2.0f,
        surfaceOffset = 0.0f,
        affectedTileTypes = new TileType[] { TileType.Grass, TileType.TallGrass },
    };

    [Header("Ash Fall")]
    public AshFallSettings ashFall = new AshFallSettings
    {
        enabled = false,
        ashColor = new Color(0.4f, 0.38f, 0.36f, 1.0f),
        emberColor = new Color(2.0f, 0.6f, 0.1f, 1.0f),
        fallSpeed = 1.0f,
        ashDensity = 4.0f,
        ashSize = 0.08f,
        emberDensity = 1.5f,
        emberSize = 0.15f,
        driftStrength = 0.25f,
        pulseSpeed = 2.0f,
        brightness = 1.5f,
        quadHeight = 4.0f,
        surfaceOffset = 0.5f,
        affectedTileTypes = new TileType[] { TileType.Volcanic },
    };

    [Header("Frost Breath")]
    public FrostBreathSettings frostBreath = new FrostBreathSettings
    {
        enabled = false,
        color = new Color(0.8f, 0.92f, 1.0f, 1.0f),
        riseSpeed = 0.25f,
        density = 2.5f,
        wispSize = 0.28f,
        swaySpeed = 0.5f,
        opacity = 0.7f,
        quadHeight = 2.5f,
        surfaceOffset = 0.3f,
        affectedTileTypes = new TileType[] { TileType.Ice },
    };

    [Header("Light Shafts")]
    public LightShaftSettings lightShafts = new LightShaftSettings
    {
        enabled = false,
        color = new Color(1.0f, 0.9f, 0.5f, 1.0f),
        density = 1.2f,
        shaftRadius = 0.18f,
        swaySpeed = 0.25f,
        swayAmount = 0.05f,
        brightness = 1.5f,
        shaftLean = new Vector2(-0.25f, 0.15f),
        quadHeight = 4.5f,
        surfaceOffset = 0.0f,
        affectedTileTypes = new TileType[] { TileType.TallGrass },
    };

    [Header("Clouds")]
    public CloudSettings clouds = new CloudSettings
    {
        enabled = false,
        color = Color.white,
        densityMultiplier = 1f,
        densityThreshold = 0.3f,
        absorption = 1f,
        noiseScale = 0.05f,
        noiseSpeed = 0.1f,
        windDir = Vector2.right,
        stepCount = 32,
        minY = 3f,
        maxY = 5f,
        edgePadding = 1,
    };
}
