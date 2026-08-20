using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class GameSession
{
    static PartySaveData _data;
    static bool _loaded;

    public static PartySaveData Data
    {
        get
        {
            if (!_loaded) Load();
            return _data;
        }
    }

    public static void Load()
    {
        _data = SaveSystem.Load() ?? new PartySaveData();
        _loaded = true;
    }

    public static void Save() => SaveSystem.Save(Data);

    public static void ResetSave()
    {
        SaveSystem.DeleteSave();
        _data = new PartySaveData();
        _loaded = true;
    }

    public static HeroSaveEntry GetOrCreateHero(string heroId)
    {
        HeroSaveEntry entry = Data.heroes.Find(h => h.heroId == heroId);
        if (entry == null)
        {
            entry = new HeroSaveEntry { heroId = heroId, level = 1 };
            Data.heroes.Add(entry);
        }
        return entry;
    }

    public static void RecordAnimaCast(string heroId, AnimaAlignment alignment)
    {
        if (alignment == AnimaAlignment.None) return;
        HeroSaveEntry entry = GetOrCreateHero(heroId);
        entry.alignment += alignment == AnimaAlignment.Light ? 1 : -1;
    }

    public static void CommitBattleResults(IEnumerable<Unit> units, int somaticPointsPerLevel = 1)
    {
        foreach (Unit unit in units)
        {
            if (unit.type != UnitType.Player) continue;

            HeroSaveEntry entry = GetOrCreateHero(unit.data.unitName);
            int levelsGained = unit.level - entry.level;
            if (levelsGained > 0)
                entry.somaticPoints += levelsGained * somaticPointsPerLevel;

            entry.level = unit.level;
            entry.currentXp = unit.currentXp;
        }
    }

    public static bool TryUnlockSomaticNode(string heroId, SomaticNodeData node)
    {
        HeroSaveEntry entry = GetOrCreateHero(heroId);
        if (entry.unlockedNodeIds.Contains(node.nodeId)) return false;
        if (entry.somaticPoints < node.pointCost) return false;
        if (node.prerequisites != null && node.prerequisites.Any(p => !entry.unlockedNodeIds.Contains(p.nodeId)))
            return false;

        entry.somaticPoints -= node.pointCost;
        entry.unlockedNodeIds.Add(node.nodeId);
        return true;
    }

    public static void AddEngrams(int amount) => Data.engrams += amount;

    public static void AddMediumToInventory(string mediumId, int quantity = 1)
    {
        InventoryEntry entry = Data.mediumInventory.Find(e => e.itemId == mediumId);
        if (entry == null)
        {
            entry = new InventoryEntry { itemId = mediumId, quantity = 0 };
            Data.mediumInventory.Add(entry);
        }
        entry.quantity += quantity;
    }

    static NodeSocket GetOrCreateNodeSocket(HeroSaveEntry entry, string nodeId)
    {
        NodeSocket socket = entry.nodeSockets.Find(s => s.nodeId == nodeId);
        if (socket == null)
        {
            socket = new NodeSocket { nodeId = nodeId, mediumId = string.Empty };
            entry.nodeSockets.Add(socket);
        }
        return socket;
    }

    public static bool SocketMedium(string heroId, string nodeId, string mediumId)
    {
        HeroSaveEntry entry = GetOrCreateHero(heroId);

        InventoryEntry stock = Data.mediumInventory.Find(e => e.itemId == mediumId);
        if (stock == null || stock.quantity <= 0) return false;

        NodeSocket socket = GetOrCreateNodeSocket(entry, nodeId);
        if (!string.IsNullOrEmpty(socket.mediumId))
            AddMediumToInventory(socket.mediumId);

        stock.quantity--;
        socket.mediumId = mediumId;
        return true;
    }

    public static List<MediumData> ResolveSocketedMediums(string heroId, MediumDatabase database)
    {
        var result = new List<MediumData>();
        if (database == null) return result;

        HeroSaveEntry entry = GetOrCreateHero(heroId);
        foreach (NodeSocket socket in entry.nodeSockets)
        {
            if (string.IsNullOrEmpty(socket.mediumId)) continue;
            MediumData medium = database.GetById(socket.mediumId);
            if (medium != null) result.Add(medium);
        }
        return result;
    }

    public static bool UnsocketMedium(string heroId, string nodeId)
    {
        HeroSaveEntry entry = GetOrCreateHero(heroId);
        NodeSocket socket = entry.nodeSockets.Find(s => s.nodeId == nodeId);
        if (socket == null || string.IsNullOrEmpty(socket.mediumId)) return false;

        string mediumId = socket.mediumId;
        socket.mediumId = string.Empty;
        AddMediumToInventory(mediumId);
        return true;
    }

    public static List<(MediumData medium, int quantity)> GetMediumInventory(MediumDatabase database, UnitData hero)
    {
        var result = new List<(MediumData medium, int quantity)>();
        if (database == null) return result;

        foreach (InventoryEntry entry in Data.mediumInventory)
        {
            if (entry.quantity <= 0) continue;
            MediumData medium = database.GetById(entry.itemId);
            if (medium == null) continue;
            if (medium.compatibleHero != null && medium.compatibleHero != hero) continue;
            result.Add((medium, entry.quantity));
        }
        return result;
    }

    public static List<InstinctiveData> ResolveGrantedInstinctives(string heroId, UnitData heroData, MediumDatabase database)
    {
        var result = new List<InstinctiveData>();
        if (heroData.somaticTree == null || database == null) return result;

        HeroSaveEntry entry = GetOrCreateHero(heroId);

        foreach (SomaticNodeData node in heroData.somaticTree)
        {
            if (node.grantedInstinctive == null || !entry.unlockedNodeIds.Contains(node.nodeId)) continue;

            string mediumId = entry.nodeSockets.Find(s => s.nodeId == node.nodeId)?.mediumId;
            if (string.IsNullOrEmpty(mediumId)) continue;

            MediumData medium = database.GetById(mediumId);
            if (medium == null) continue;

            result.Add(BuildEnhancedInstinctive(node.grantedInstinctive, medium));
        }
        return result;
    }

    static InstinctiveData BuildEnhancedInstinctive(InstinctiveData baseInstinctive, MediumData medium)
    {
        InstinctiveData enhanced = Object.Instantiate(baseInstinctive);
        if (medium.instinctiveModifiers == null) return enhanced;

        foreach (InstinctiveModifier mod in medium.instinctiveModifiers)
        {
            switch (mod.stat)
            {
                case InstinctiveStat.Damage:
                    enhanced.minDamage += mod.amount;
                    enhanced.maxDamage += mod.amount;
                    break;
                case InstinctiveStat.Range:
                    enhanced.range += mod.amount;
                    break;
                case InstinctiveStat.AoeSize:
                    enhanced.aoeSize += mod.amount;
                    break;
                case InstinctiveStat.Heal:
                    enhanced.healAmount += mod.amount;
                    break;
                case InstinctiveStat.Duration:
                    if ((enhanced.tags & InstinctiveTag.Taunt) != 0) enhanced.tauntDuration += mod.amount;
                    if ((enhanced.tags & InstinctiveTag.TileStatus) != 0) enhanced.tileStatusDuration += mod.amount;
                    if ((enhanced.tags & InstinctiveTag.BonusActionPoints) != 0) enhanced.apBonusDuration += mod.amount;
                    break;
            }
        }
        return enhanced;
    }
}
