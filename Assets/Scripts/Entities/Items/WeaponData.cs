using UnityEngine;

public enum WeaponCategory { Melee, Ranged }

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Tactics/Weapon")]
public class WeaponData : ScriptableObject
{
    public string weaponName;
    public WeaponCategory category;
    public int minAttackBonus;
    public int maxAttackBonus;
    public int range;

    public int RollAttackBonus() => Random.Range(minAttackBonus, maxAttackBonus + 1);
}
