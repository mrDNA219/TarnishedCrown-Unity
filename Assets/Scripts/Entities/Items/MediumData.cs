using UnityEngine;
using UnityEngine.Serialization;

public enum MediumStat { Attack, Defense, MaxHp, Speed, MoveRange, Luck, MagicPower, MagicResist }

[System.Serializable]
public struct MediumModifier
{
    public MediumStat stat;
    public int amount;
}

public enum InstinctiveStat { Damage, Range, Duration, AoeSize, Heal }

[System.Serializable]
public struct InstinctiveModifier
{
    public InstinctiveStat stat;
    public int amount;
}

[CreateAssetMenu(fileName = "NewMedium", menuName = "Tactics/Medium")]
public class MediumData : ScriptableObject
{
    [FormerlySerializedAs("gemId")] public string mediumId;
    [FormerlySerializedAs("gemName")] public string mediumName;
    [TextArea] public string description;
    public Sprite icon;

    //per-hero themed socket art
    public UnitData compatibleHero;

    public MediumModifier[] modifiers;
    public InstinctiveModifier[] instinctiveModifiers;
}
