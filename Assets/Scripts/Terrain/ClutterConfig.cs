using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Tactics/Clutter Config", fileName = "ClutterConfig")]
public class ClutterConfig : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Mesh mesh;
        public Material material;
        [Range(0, 20)] public int countPerTile = 3;
        public Vector2 scaleRange = new Vector2(0.05f, 0.15f);
        public bool randomRotateY = true;
        public Vector3 rotationOffset = Vector3.zero;
        public float yOffset = 0f;
    }

    public TileType tileType;
    public Entry[] entries;
}
