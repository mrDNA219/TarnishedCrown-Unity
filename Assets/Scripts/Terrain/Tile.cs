using UnityEngine;

public enum TileType {Grass, TallGrass, Stone, Water, Cursed, Molten, Swamp, Bog, Fungal, Ice, Snow, Volcanic, Obsidian}

public enum TileStatusType { None, Blessed, Cursed, Ignite, Freeze, Douse, Quake, Blush}

public class Tile
{

    public Vector2Int gridPosition;
    public TileType type;
    public int height;
    public bool isWalkable;
    public Unit occupant;

    public TileStatusType status = TileStatusType.None;
    public int statusTurnsRemaining;

    public Tile(Vector2Int gridPosition, int height, TileType type, bool isWalkable)
    {
        this.gridPosition = gridPosition;
        this.height = height;
        this.type = type;
        this.isWalkable = isWalkable;
        this.occupant = null;
    }

    public Vector3 WorldPosition(float tileSize, float heightStep)
    {
        return new Vector3(gridPosition.x * tileSize, height * heightStep, gridPosition.y * tileSize);
    }
}
