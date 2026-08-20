using UnityEngine;

[CreateAssetMenu(fileName = "NewLevelingCurve", menuName = "Tactics/Leveling Curve")]
public class LevelingCurve : ScriptableObject
{
    public int baseXp = 100;
    public float growthRate = 1.5f;

    public int XpRequiredForLevel(int level) =>
        Mathf.RoundToInt(baseXp * Mathf.Pow(Mathf.Max(0, level - 1), growthRate));
}
