using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "NewTileStatusEffectDatabase", menuName = "Tactics/Tile Status Effect Database")]
public class TileStatusEffectDatabase : ScriptableObject
{
    public TileStatusEffectData[] allEffects;
    public TileStatusEffectData GetByStatus(TileStatusType status) => allEffects.FirstOrDefault(e => e.status == status);
}
