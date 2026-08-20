using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "NewMediumDatabase", menuName = "Tactics/Medium Database")]
public class MediumDatabase : ScriptableObject
{
    [FormerlySerializedAs("allGems")] public MediumData[] allMediums;

    public MediumData GetById(string mediumId) => allMediums.FirstOrDefault(m => m.mediumId == mediumId);
}
