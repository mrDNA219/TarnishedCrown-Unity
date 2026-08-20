using System;
using System.Collections.Generic;
using UnityEngine.Serialization;

[Serializable]
public class PartySaveData
{
    public List<HeroSaveEntry> heroes = new();
    [FormerlySerializedAs("gemInventory")] public List<InventoryEntry> mediumInventory = new();
    public int engrams;
    public string currentSceneId = "CampScene";
}

[Serializable]
public class HeroSaveEntry
{
    public string heroId;
    public int level = 1;
    public int currentXp;
    public int alignment;
    [FormerlySerializedAs("skillPoints")] public int somaticPoints;
    public List<string> unlockedAnimaIds = new();
    public List<string> unlockedNodeIds = new();
    public List<NodeSocket> nodeSockets = new();
}

//keyed by nodeId
[Serializable]
public class NodeSocket
{
    public string nodeId;
    public string mediumId;
}

[Serializable]
public class InventoryEntry
{
    public string itemId;
    public int quantity;
}
