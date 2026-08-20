using UnityEngine;

[CreateAssetMenu(fileName = "NewTileStatusSynergy", menuName = "Tactics/Tile Status Synergy")]
public class TileStatusSynergyData : ScriptableObject
{
    public string synergyName;
    public TileStatusType statusA;
    public TileStatusType statusB;
    public int amount;
    public bool isHeal;

    public bool Matches(TileStatusType existing, TileStatusType incoming) =>
        (statusA == existing && statusB == incoming) || (statusA == incoming && statusB == existing);
}
