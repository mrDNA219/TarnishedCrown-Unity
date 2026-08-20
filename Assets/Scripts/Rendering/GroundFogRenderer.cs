using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GroundFogRenderer : MonoBehaviour
{
    Material _mat;

    void Awake()
    {
        _mat = new Material(Shader.Find("Tactics/Environment/GroundFog"));
        GetComponent<MeshRenderer>().material = _mat;
    }

    public void Configure(GroundFogSettings s, MapGrid grid)
    {
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        GetComponent<MeshFilter>().mesh = BuildMesh(s, grid);

        _mat.SetColor("_FogColor", s.fogColor);
        _mat.SetFloat("_DensityMultiplier", s.densityMultiplier);
        _mat.SetFloat("_Patchiness", s.patchiness);
        _mat.SetFloat("_NoiseScale", s.noiseScale);
        _mat.SetFloat("_WindSpeed", s.windSpeed);
        _mat.SetVector("_WindDir", new Vector4(s.windDir.x, s.windDir.y, 0, 0));
        _mat.SetFloat("_StepCount", s.stepCount);
        _mat.SetFloat("_QuadHeight", s.quadHeight);
    }

    static Mesh BuildMesh(GroundFogSettings s, MapGrid grid)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        float ts = grid.tileSize;
        float hs = grid.heightStep;
        float halfTs = ts * 0.5f;

        foreach (var tile in grid.AllTiles())
        {
            if (!IsMatch(tile.type, s)) continue;

            float wx = tile.gridPosition.x * ts;
            float wy = tile.height * hs + s.surfaceOffset;
            float wz = tile.gridPosition.y * ts;

            AddBox(verts, uvs, tris, wx, wy, wz, halfTs, s.quadHeight);
        }

        var mesh = new Mesh { name = "GroundFogMesh" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddBox(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
        float wx, float wy, float wz, float halfTs, float height)
    {
        int i = verts.Count;

        verts.Add(new Vector3(wx - halfTs, wy, wz - halfTs)); //0
        verts.Add(new Vector3(wx + halfTs, wy, wz - halfTs)); //1
        verts.Add(new Vector3(wx + halfTs, wy, wz + halfTs)); //2
        verts.Add(new Vector3(wx - halfTs, wy, wz + halfTs)); //3
        verts.Add(new Vector3(wx - halfTs, wy + height, wz - halfTs)); //4
        verts.Add(new Vector3(wx + halfTs, wy + height, wz - halfTs)); //5
        verts.Add(new Vector3(wx + halfTs, wy + height, wz + halfTs)); //6
        verts.Add(new Vector3(wx - halfTs, wy + height, wz + halfTs)); //7

        //bottom
        for (int j = 0; j < 4; j++) uvs.Add(new Vector2(0, 0)); 
        //top
        for (int j = 0; j < 4; j++) uvs.Add(new Vector2(0, 1)); 

        //Bottom Y-
        tris.Add(i+0); tris.Add(i+2); tris.Add(i+1);
        tris.Add(i+0); tris.Add(i+3); tris.Add(i+2);
        //Top Y+
        tris.Add(i+4); tris.Add(i+5); tris.Add(i+6);
        tris.Add(i+4); tris.Add(i+6); tris.Add(i+7);
        //Front Z-
        tris.Add(i+0); tris.Add(i+1); tris.Add(i+5);
        tris.Add(i+0); tris.Add(i+5); tris.Add(i+4);
        //Back Z+
        tris.Add(i+2); tris.Add(i+3); tris.Add(i+7);
        tris.Add(i+2); tris.Add(i+7); tris.Add(i+6);
        //Left X-
        tris.Add(i+3); tris.Add(i+0); tris.Add(i+4);
        tris.Add(i+3); tris.Add(i+4); tris.Add(i+7);
        //Right X+
        tris.Add(i+1); tris.Add(i+2); tris.Add(i+6);
        tris.Add(i+1); tris.Add(i+6); tris.Add(i+5);
    }

    static bool IsMatch(TileType type, GroundFogSettings s)
    {
        if (s.affectedTileTypes == null) return false;
        foreach (var t in s.affectedTileTypes)
        {
            if (t == type) return true;
        }
        return false;
    }
}
