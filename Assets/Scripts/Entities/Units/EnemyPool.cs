using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyPool", menuName = "Tactics/Enemy Pool")]
public class EnemyPool : ScriptableObject
{
    public UnitData[] enemies;
}
