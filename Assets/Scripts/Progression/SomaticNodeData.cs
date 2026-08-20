using UnityEngine;

[CreateAssetMenu(fileName = "NewSomaticNode", menuName = "Tactics/Somatic Node")]
public class SomaticNodeData : ScriptableObject
{
    public string nodeId;
    public string nodeName;
    [TextArea] public string description;
    public int pointCost = 1;
    public SomaticNodeData[] prerequisites;

    public Vector2 treePosition;

    public InstinctiveData grantedInstinctive;
}
