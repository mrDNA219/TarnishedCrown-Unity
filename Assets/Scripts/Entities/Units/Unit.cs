using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum UnitType { Player, Enemy }

public class Unit
{
    public UnitData data;
    public UnitType type;
    public event Action<int> OnHpChanged;
    public event Action<int> OnActionPointsChanged;
    public event Action<int> OnXpChanged;
    public event Action OnTileStatusChanged;

    public int level;
    public int currentXp;
    public int maxHp;
    public int attack;
    public int defense;
    public int speed;
    public int luck;
    public int magicPower;
    public int magicResist;
    public int currentHp;
    public Vector2Int gridPosition;

    int _actionPoints;
    public int actionPoints
    {
        get => _actionPoints;
        set { _actionPoints = value; OnActionPointsChanged?.Invoke(_actionPoints); }
    }
    public Unit forcedTarget;
    public int forcedTargetTurns;
    public bool hasMovedThisTurn;

    public List<Item> inventory = new();
    public List<StatusEffect> statusEffects = new();

    List<MediumData> _socketedMediums = new();
    List<MediumModifier> _tileStatusModifiers = new();
    int _moveRangeBonus;
    public bool isAlive => currentHp > 0;
    public int moveRange => data.moveRange + _moveRangeBonus;

    public Unit(UnitData data, Vector2Int startPosition, int level = 1, int currentXp = 0, IEnumerable<MediumData> socketedMediums = null)
    {
        this.data = data;
        this.type = data.unitType;
        this.level = Mathf.Max(1, level);
        this.currentXp = currentXp;
        _socketedMediums = socketedMediums?.ToList() ?? new List<MediumData>();

        RecalculateStats();
        this.currentHp = maxHp;
        this.gridPosition = startPosition;
        this.actionPoints = data.maxActionPoints;
    }

    public void ResetTurnState()
    {
        actionPoints = data.maxActionPoints;
        hasMovedThisTurn = false;

        if (forcedTarget != null)
        {
            forcedTargetTurns--;
            if (forcedTargetTurns <= 0)
                forcedTarget = null;
        }

        for (int i = statusEffects.Count - 1; i >= 0; i--)
        {
            StatusEffect effect = statusEffects[i];
            if (effect.kind == StatusEffectKind.BonusActionPoints)
                actionPoints += effect.magnitude;

            effect.duration--;
            if (effect.duration <= 0)
                statusEffects.RemoveAt(i);
        }
    }

    public void ApplyStatusEffect(StatusEffect effect)
    {
        statusEffects.RemoveAll(e => e.effectName == effect.effectName);
        statusEffects.Add(effect);
    }

    public void TakeDamage(int amount)
    {
        currentHp = Mathf.Max(0, currentHp - amount);
        OnHpChanged?.Invoke(currentHp);
    }

    public void Heal(int amount)
    {
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        OnHpChanged?.Invoke(currentHp);
    }

    public void SetTileStatusModifiers(IEnumerable<MediumModifier> modifiers)
    {
        _tileStatusModifiers = modifiers?.ToList() ?? new List<MediumModifier>();
        RecalculateStats();
        currentHp = Mathf.Min(currentHp, maxHp); 
        OnHpChanged?.Invoke(currentHp);
        OnTileStatusChanged?.Invoke();
    }

    public bool GainXp(int amount, LevelingCurve curve)
    {
        if (curve == null || amount <= 0) return false;

        currentXp += amount;
        bool leveledUp = false;
        while (currentXp >= curve.XpRequiredForLevel(level + 1))
        {
            currentXp -= curve.XpRequiredForLevel(level + 1);
            level++;
            int previousMaxHp = maxHp;
            RecalculateStats();
            currentHp += maxHp - previousMaxHp; 
            leveledUp = true;
        }

        OnXpChanged?.Invoke(currentXp);
        if (leveledUp) OnHpChanged?.Invoke(currentHp);
        return leveledUp;
    }

    void RecalculateStats()
    {
        UnitStats stats = data.GetStatsAtLevel(level);
        maxHp = stats.maxHp;
        attack = stats.attack;
        defense = stats.defense;
        speed = stats.speed;
        luck = stats.luck;
        magicPower = stats.magicPower;
        magicResist = stats.magicResist;
        _moveRangeBonus = 0;

        foreach (MediumData medium in _socketedMediums)
            if (medium?.modifiers != null)
                ApplyModifiers(medium.modifiers);

        ApplyModifiers(_tileStatusModifiers);
    }

    void ApplyModifiers(IEnumerable<MediumModifier> modifiers)
    {
        foreach (MediumModifier mod in modifiers)
        {
            switch (mod.stat)
            {
                case MediumStat.Attack: attack += mod.amount; break;
                case MediumStat.Defense: defense += mod.amount; break;
                case MediumStat.MaxHp: maxHp += mod.amount; break;
                case MediumStat.Speed: speed += mod.amount; break;
                case MediumStat.Luck: luck += mod.amount; break;
                case MediumStat.MagicPower: magicPower += mod.amount; break;
                case MediumStat.MagicResist: magicResist += mod.amount; break;
                case MediumStat.MoveRange: _moveRangeBonus += mod.amount; break;
            }
        }
    }
}
