using UnityEngine;

public enum EnemyArchetype { Melee, Ranged, Support }

[CreateAssetMenu(fileName = "NewEnemyAIProfile", menuName = "Tactics/Enemy AI Profile")]
public class EnemyAIProfile : ScriptableObject
{
    public EnemyArchetype archetype = EnemyArchetype.Melee;

    public int retreatBuffer = 0;

    [Range(0, 100)] public int healThresholdPercent = 50;
}
