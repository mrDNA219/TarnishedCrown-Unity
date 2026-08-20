using System.Collections.Generic;
using UnityEngine;

public enum TargetType { Self, Enemy, Ally, EmptyTile, Ground }

public enum TargetingProfile { Single, Area, Line }

[System.Flags]
public enum InstinctiveTag
{
    None = 0,
    Taunt = 1 << 0,
    Offensive = 1 << 1,
    Movement = 1 << 2,
    TileStatus = 1 << 3,
    Heal = 1 << 4,
    BonusActionPoints = 1 << 5,
}

public enum AnimaAlignment { None, Light, Dark }

[CreateAssetMenu(fileName = "NewInstinctive", menuName = "Tactics/Instinctive")]
public class InstinctiveData : ScriptableObject
{
    public string instinctiveName;
    public TargetType targetType;
    public InstinctiveTag tags;
    public int range;
    public int tauntDuration;
    public int minDamage;
    public int maxDamage;
    public int healAmount;
    public AnimaAlignment alignment = AnimaAlignment.None;
    public string animaFamilyId;
    public TileStatusType tileStatus;
    public int tileStatusDuration = -1;
    public int apBonus;
    public int apBonusDuration = 1;
    public TargetingProfile targetingProfile = TargetingProfile.Single;
    public int aoeSize = 1;

    [Header("VFX")]
    public SpellVfxProfile vfx; 

    public int RollDamage() => Random.Range(minDamage, maxDamage + 1);

    public IEnumerable<Vector2Int> GetAffectedTiles(Vector2Int casterPosition, Vector2Int center)
    {
        if (targetingProfile == TargetingProfile.Line)
        {
            bool skippedOrigin = false;
            foreach (Vector2Int pos in TraceLine(casterPosition, center))
            {
                if (!skippedOrigin) { skippedOrigin = true; continue; }
                yield return pos;
            }
            yield break;
        }

        if (targetingProfile != TargetingProfile.Area)
        {
            yield return center;
            yield break;
        }

        for (int dx = -aoeSize; dx <= aoeSize; dx++)
        {
            for (int dy = -aoeSize; dy <= aoeSize; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > aoeSize) continue;
                yield return center + new Vector2Int(dx, dy);
            }
        }
    }

    static IEnumerable<Vector2Int> TraceLine(Vector2Int from, Vector2Int to)
    {
        int x = from.x, y = from.y;
        int dx = Mathf.Abs(to.x - x), sx = to.x > x ? 1 : -1;
        int dy = -Mathf.Abs(to.y - y), sy = to.y > y ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            yield return new Vector2Int(x, y);
            if (x == to.x && y == to.y) yield break;

            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x += sx; }
            if (e2 <= dx) { err += dx; y += sy; }
        }
    }
}
