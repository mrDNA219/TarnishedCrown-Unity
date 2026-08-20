using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CloudRenderer : MonoBehaviour
{
    [Header("Appearance")]
    [ColorUsage(true, true)] public Color cloudColor = Color.white;
    [Range(0f, 5f)] public float densityMultiplier = 1f;
    [Range(0f, 1f)] public float densityThreshold = 0.3f;
    [Range(0f, 5f)] public float absorption = 1f;

    [Header("Shape")]
    [Range(0.001f, 0.5f)] public float noiseScale = 0.05f;

    [Header("Wind")]
    [Range(0f, 2f)] public float noiseSpeed = 0.1f;
    public Vector2 windDir = Vector2.right;

    [Header("Quality")]
    [Range(4, 64)] public int stepCount = 32;

    [Header("Grid Fit")]
    public MapGrid grid;
    [Tooltip("Extra tiles of padding added on each side beyond the grid footprint.")]
    public int edgePadding = 1;

    Material _mat;

    void Awake()
    {
        GetComponent<MeshFilter>().sharedMesh = BuildSlabMesh();
        _mat = new Material(Shader.Find("Tactics/Environment/VolumetricCloud"));
        GetComponent<MeshRenderer>().material = _mat;
    }

    public void Configure(CloudSettings s, MapGrid mapGrid)
    {
        grid = mapGrid;
        cloudColor = s.color;
        densityMultiplier = s.densityMultiplier;
        densityThreshold = s.densityThreshold;
        absorption = s.absorption;
        noiseScale = s.noiseScale;
        noiseSpeed = s.noiseSpeed;
        windDir = s.windDir;
        stepCount = s.stepCount;
        edgePadding = s.edgePadding;

        float yJitter = Random.Range(0.05f, 0.45f);
        float centerY = (s.minY + s.maxY) * 0.5f + yJitter;
        float heightY = Mathf.Max(s.maxY - s.minY, 0.01f);
        transform.position = new Vector3(transform.position.x, centerY, transform.position.z);
        transform.localScale = new Vector3(transform.localScale.x, heightY, transform.localScale.z);

        FitToGrid();
        PushProperties();
    }

    void FitToGrid()
    {
        if (grid == null) return;
        float ts = grid.tileSize;
        float centerX = (grid.width - 1) * ts * 0.5f;
        float centerZ = (grid.depth - 1) * ts * 0.5f;
        float scaleX = (grid.width + edgePadding * 2) * ts;
        float scaleZ = (grid.depth + edgePadding * 2) * ts;

        transform.position = new Vector3(centerX, transform.position.y, centerZ);
        transform.localScale = new Vector3(scaleX, transform.localScale.y, scaleZ);
    }

    void PushProperties()
    {
        float centerY = transform.position.y;
        float halfH = transform.localScale.y * 0.5f;

        _mat.SetColor("_CloudColor", cloudColor);
        _mat.SetFloat("_DensityMultiplier", densityMultiplier);
        _mat.SetFloat("_DensityThreshold", densityThreshold);
        _mat.SetFloat("_Absorption", absorption);
        _mat.SetFloat("_NoiseScale", noiseScale);
        _mat.SetFloat("_NoiseSpeed", noiseSpeed);
        _mat.SetVector("_WindDir", new Vector4(windDir.x, 0f, windDir.y, 0f));
        _mat.SetFloat("_StepCount", stepCount);
        _mat.SetFloat("_CloudMinY", centerY - halfH);
        _mat.SetFloat("_CloudMaxY", centerY + halfH);
    }

    static Mesh BuildSlabMesh()
    {
        var mesh = new Mesh { name = "CloudSlab" };

        mesh.vertices = new Vector3[]
        {
            new(-0.5f, -0.5f, -0.5f), new( 0.5f, -0.5f, -0.5f),
            new( 0.5f, -0.5f,  0.5f), new(-0.5f, -0.5f,  0.5f),
            new(-0.5f,  0.5f, -0.5f), new( 0.5f,  0.5f, -0.5f),
            new( 0.5f,  0.5f,  0.5f), new(-0.5f,  0.5f,  0.5f),
        };

        mesh.triangles = new int[]
        {
            0, 2, 1,  0, 3, 2,   
            4, 5, 6,  4, 6, 7,   
            0, 1, 5,  0, 5, 4,   
            2, 3, 7,  2, 7, 6,   
            3, 0, 4,  3, 4, 7,   
            1, 2, 6,  1, 6, 5,   
        };

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (_mat == null) return;
        if (grid != null) FitToGrid();
        PushProperties();
    }
#endif
}
