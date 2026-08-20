using UnityEngine;
using UnityEditor;
using System.IO;

public static class FogNoiseGenerator
{
    [MenuItem("Tools/Generate Fog Noise 3D Texture")]
    static void Generate()
    {
        const int size = 32;

        var tex = new Texture3D(size, size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;

        var colors = new Color[size * size * size];

        for (int z = 0; z < size; z++)
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float fx = (float)x / size;
            float fy = (float)y / size;
            float fz = (float)z / size;

            // Three octaves of Perlin noise combined across axes to fake 3D volume
            float n = Mathf.PerlinNoise(fx * 4f + 0.5f, fy * 4f + 0.5f) * 0.5f
                    + Mathf.PerlinNoise(fy * 4f + 1.3f, fz * 4f + 0.7f) * 0.3f
                    + Mathf.PerlinNoise(fx * 8f + 0.9f, fz * 8f + 1.1f) * 0.2f;

            colors[x + y * size + z * size * size] = new Color(n, n, n, n);
        }

        tex.SetPixels(colors);
        tex.Apply();

        const string dir = "Assets/Textures";
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        const string path = dir + "/FogNoise3D.asset";
        AssetDatabase.CreateAsset(tex, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[FogNoiseGenerator] Saved to {path}");
        EditorGUIUtility.PingObject(tex);
    }
}
