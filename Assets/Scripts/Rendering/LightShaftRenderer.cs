using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LightShaftRenderer : MonoBehaviour
{
    Material _mat;

    void Awake()
    {
        _mat = new Material(Shader.Find("Tactics/Environment/LightShaft"));
        GetComponent<MeshRenderer>().material = _mat;
    }

    public void Configure(LightShaftSettings s, MapGrid grid)
    {
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        GetComponent<MeshFilter>().mesh = BuildMesh(s, grid);

        _mat.SetColor("_ShaftColor", s.color);
        _mat.SetFloat("_Density", s.density);
        _mat.SetFloat("_ShaftRadius", s.shaftRadius);
        _mat.SetFloat("_SwaySpeed", s.swaySpeed);
        _mat.SetFloat("_SwayAmount", s.swayAmount);
        _mat.SetFloat("_Brightness", s.brightness);
        _mat.SetVector("_ShaftLean", s.shaftLean);
    }

    static Mesh BuildMesh(LightShaftSettings s, MapGrid grid)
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

            AddQuad(verts, uvs, tris, new Vector3(wx - halfTs, wy, wz), new Vector3(wx + halfTs, wy, wz), s.quadHeight);
            AddQuad(verts, uvs, tris, new Vector3(wx, wy, wz - halfTs), new Vector3(wx, wy, wz + halfTs), s.quadHeight);
        }

        var mesh = new Mesh { name = "LightShaftMesh" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
        Vector3 bottomLeft, Vector3 bottomRight, float height)
    {
        int i = verts.Count;
        Vector3 up = Vector3.up * height;
        verts.Add(bottomLeft); verts.Add(bottomRight);
        verts.Add(bottomRight + up); verts.Add(bottomLeft + up);
        uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
        tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
    }

    static bool IsMatch(TileType type, LightShaftSettings s)
    {
        if (s.affectedTileTypes == null) return false;
        foreach (var t in s.affectedTileTypes)
        {
            if (t == type) return true;
        }
        return false;
    }
}
