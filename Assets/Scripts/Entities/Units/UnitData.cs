using UnityEngine;
using UnityEngine.Serialization;

[System.Serializable]
public class StatGrowth
{
    public int hpPerLevel;
    public int attackPerLevel;
    public int defensePerLevel;
    public int speedPerLevel;
    public int luckPerLevel;
    public int magicPowerPerLevel;
    public int magicResistPerLevel;
}

public struct UnitStats
{
    public int maxHp;
    public int attack;
    public int defense;
    public int speed;
    public int luck;
    public int magicPower;
    public int magicResist;
}

[CreateAssetMenu(fileName = "NewUnitData", menuName = "Tactics/Unit Data")]
public class UnitData : ScriptableObject
{
    public string unitName;
    public GameObject prefab;
    public UnitType unitType;
    public int maxHp;
    public int attack;
    public int defense;
    public int speed;
    public int luck;
    public int magicPower;
    public int magicResist;
    public int moveRange;
    public int maxActionPoints = 2;
    public int threatValue;
    public int xpReward;
    public StatGrowth growth;
    public WeaponData weapon;
    public InstinctiveData[] instinctives;
    public EnemyAIProfile aiProfile;
    [FormerlySerializedAs("skillTree")] public SomaticNodeData[] somaticTree;
    public Sprite somaticTreeBackground;
    
    public UnitStats GetStatsAtLevel(int level)
    {
        int levelsGained = Mathf.Max(0, level - 1);
        return new UnitStats
        {
            maxHp = maxHp + growth.hpPerLevel * levelsGained,
            attack = attack + growth.attackPerLevel * levelsGained,
            defense = defense + growth.defensePerLevel * levelsGained,
            speed = speed + growth.speedPerLevel * levelsGained,
            luck = luck + growth.luckPerLevel * levelsGained,
            magicPower = magicPower + growth.magicPowerPerLevel * levelsGained,
            magicResist = magicResist + growth.magicResistPerLevel * levelsGained,
        };
    }
}
