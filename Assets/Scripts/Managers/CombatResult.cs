using UnityEngine;

public class CombatResult
{
    public Unit Attacker;
    public Unit Defender;
    public int DamageDealt;
    public bool IsCrit;
    public bool IsHeal;
    public bool DefenderDied;
    public Vector2Int AttackerPosition;
    public Vector2Int DefenderPosition;
}
