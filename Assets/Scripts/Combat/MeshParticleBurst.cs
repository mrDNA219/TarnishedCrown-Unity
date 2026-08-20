using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshParticleBurst : MonoBehaviour, IVfxModuleEffect
{
    static readonly int TintProp = Shader.PropertyToID("_TintColor");
    static readonly int BurstProgressProp = Shader.PropertyToID("_BurstProgress");
    static readonly int SeedOffsetProp = Shader.PropertyToID("_BurstSeedOffset");

    [Header("Particle Mesh (baked once, reused across every Play() from the pool)")]
    public int quadCount = 24;
    public float baseTravelDistance = 0.6f;
    public float baseUpBias = 0.15f;

    [Header("Timing")]
    public float duration = 0.5f;
    public AnimationCurve progressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Converging Motes")]
    public bool converge = false;

    Mesh _mesh;
    Material _mat;
    float _elapsed;
    float _playDuration;
    Action _onFinished;

    void Awake()
    {
        _mesh = BuildMesh();
        GetComponent<MeshFilter>().mesh = _mesh;
    }

    public void Play(Color? tintOverride = null, float? durationOverride = null, Action onFinished = null)
    {
        _mat = GetComponent<MeshRenderer>().material;
        _mat.SetColor(TintProp, tintOverride ?? Color.white);

        _mat.SetFloat(SeedOffsetProp, UnityEngine.Random.Range(0f, 1000f));

        _playDuration = Mathf.Max(0.05f, durationOverride ?? duration);
        _onFinished = onFinished;
        _elapsed = 0f;
        _mat.SetFloat(BurstProgressProp, converge ? 1f : 0f);
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _playDuration);
        float progress = progressCurve.Evaluate(t);
        _mat.SetFloat(BurstProgressProp, converge ? 1f - progress : progress);

        if (t >= 1f)
            Finish();
    }

    void Finish()
    {
        _onFinished?.Invoke();
        _onFinished = null;

        if (TryGetComponent(out PooledVfxHandle handle))
            handle.Release();
        else
            Destroy(gameObject);
    }

    Mesh BuildMesh()
    {
        var verts = new List<Vector3>(quadCount * 4);
        var uvs = new List<Vector2>(quadCount * 4);
        var colors = new List<Color>(quadCount * 4);
        var tris = new List<int>(quadCount * 6);

        for (int i = 0; i < quadCount; i++)
        {
            float baseAngle = (i / (float)quadCount) * Mathf.PI * 2f;
            float angle = baseAngle + UnityEngine.Random.Range(-0.3f, 0.3f);

            float speedMul = UnityEngine.Random.Range(0.7f, 1.3f);
            float sizeMul = UnityEngine.Random.Range(0.7f, 1.3f);
            float spinSeed = UnityEngine.Random.value;
            float seedId = i / (float)quadCount;

            float travel = baseTravelDistance * speedMul;
            Vector3 rest = new Vector3(Mathf.Cos(angle) * travel, baseUpBias * speedMul, Mathf.Sin(angle) * travel);

            Color seed = new Color(seedId, speedMul, sizeMul, spinSeed);

            AddParticleQuad(verts, uvs, colors, tris, rest, seed);
        }

        var mesh = new Mesh { name = "MeshParticleBurst" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        Bounds b = mesh.bounds;
        mesh.bounds = new Bounds(b.center, b.size * 1.3f + Vector3.one * 0.6f);
        return mesh;
    }

    static void AddParticleQuad(List<Vector3> verts, List<Vector2> uvs, List<Color> colors, List<int> tris,
        Vector3 restPos, Color seed)
    {
        int i = verts.Count;

        verts.Add(restPos); verts.Add(restPos); verts.Add(restPos); verts.Add(restPos);
        uvs.Add(new Vector2(-0.5f, -0.5f));
        uvs.Add(new Vector2(0.5f, -0.5f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        uvs.Add(new Vector2(-0.5f, 0.5f));
        colors.Add(seed); colors.Add(seed); colors.Add(seed); colors.Add(seed);

        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
    }
}
