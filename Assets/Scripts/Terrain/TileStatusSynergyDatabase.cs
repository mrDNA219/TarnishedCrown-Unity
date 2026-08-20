using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "NewTileStatusSynergyDatabase", menuName = "Tactics/Tile Status Synergy Database")]
public class TileStatusSynergyDatabase : ScriptableObject
{
    public TileStatusSynergyData[] allSynergies;
    public TileStatusSynergyData GetSynergy(TileStatusType existing, TileStatusType incoming) =>
        allSynergies.FirstOrDefault(s => s.Matches(existing, incoming));
}
