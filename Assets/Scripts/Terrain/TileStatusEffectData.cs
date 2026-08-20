using UnityEngine;

[System.Flags]
public enum AffectedUnitTypes { None = 0, Player = 1 << 0, Enemy = 1 << 1, Both = Player | Enemy }

[CreateAssetMenu(fileName = "NewTileStatusEffect", menuName = "Tactics/Tile Status Effect")]
public class TileStatusEffectData : ScriptableObject
{
    public TileStatusType status;
    public AffectedUnitTypes affects = AffectedUnitTypes.Both;

    [Header("Movement")]
    public int terrainMoveCost;

    [Header("Per-Round")]
    public int hpPerRound;

    [Header("While Standing On Tile")]
    public MediumModifier[] statModifiers;

    public bool AppliesTo(UnitType type) => type switch
    {
        UnitType.Player => (affects & AffectedUnitTypes.Player) != 0,
        UnitType.Enemy => (affects & AffectedUnitTypes.Enemy) != 0,
        _ => false
    };
}
