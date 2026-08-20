using System;
using System.Collections.Generic;
using UnityEngine;

public class CombatManager : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public UnitRenderer unitRenderer;
    public SelectionManager selectionManager;
    public BattleStateManager stateManager;
    public TurnManager turnManager;
    public TileHighlighter highlighter;

    [Header("Projectile FX")]
    public GameObject projectilePrefab;

    [Header("Progression")]
    public LevelingCurve levelingCurve;

    [Header("Combat Math")]
    [Range(0f, 1f)] public float baseCritChance = 0.1f;
    public float critChancePerLuck = 0.02f; 
    public float critMultiplier = 1.5f;
    [Range(0f, 1f)] public float damageVariance = 0.15f; 

    public event Action<CombatResult> OnCombatResolved;

    public WeaponData ActiveWeapon => _activeWeapon;

    HashSet<Vector2Int> _attackableTiles = new();
    WeaponData _activeWeapon;
    bool _isActive;
    bool _resolving;

    void OnEnable()
    {
        selectionManager.OnTileSelected += HandleTileSelected;
        stateManager.OnStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        selectionManager.OnTileSelected -= HandleTileSelected;
        stateManager.OnStateChanged -= HandleStateChanged;
    }

    public void EnterMeleeTargetingMode() => EnterWeaponTargetingMode();
    public void EnterRangedTargetingMode() => EnterWeaponTargetingMode();

    void EnterWeaponTargetingMode()
    {
        Unit unit = stateManager.ActiveUnit;
        if (unit == null || unit.actionPoints <= 0) return;

        WeaponData weapon = unit.data.weapon;
        if (weapon == null) return;

        bool ranged = weapon.category == WeaponCategory.Ranged;
        _attackableTiles = ranged
            ? GetRangedAttackableTiles(unit.gridPosition, weapon.range)
            : GetMeleeAttackableTiles(unit.gridPosition, weapon.range);
        if (_attackableTiles.Count == 0) return;

        _activeWeapon = weapon;
        if (ranged)
            highlighter.ShowRangedAttackable(_attackableTiles);
        else
            highlighter.ShowAttackable(_attackableTiles);
        _isActive = true;
        stateManager.TransitionTo(BattleState.TargetingMode);
    }

    void HandleTileSelected(Vector2Int position, Unit occupant)
    {
        if (stateManager.CurrentState != BattleState.TargetingMode || _resolving) return;

        if (!_attackableTiles.Contains(position))
        {
            _isActive = false;
            highlighter.ClearHighlights();
            _attackableTiles.Clear();
            _activeWeapon = null;
            stateManager.TransitionTo(BattleState.UnitSelected);
            return;
        }

        Tile tile = grid.GetTile(position);
        if (tile?.occupant == null) return;

        Unit attacker = stateManager.ActiveUnit;
        if (tile.occupant.type == attacker.type) return;

        Unit defender = tile.occupant;
        WeaponData weapon = _activeWeapon;
        _isActive = false;
        highlighter.ClearHighlights();
        _attackableTiles.Clear();
        _activeWeapon = null;

        if (weapon != null && weapon.category == WeaponCategory.Ranged && projectilePrefab != null)
        {
            _resolving = true;
            GameObject obj = Instantiate(projectilePrefab, grid.TileWorldPos(attacker.gridPosition), Quaternion.identity);
            obj.GetComponent<Projectile>().Launch(
                grid.TileWorldPos(attacker.gridPosition),
                grid.TileWorldPos(defender.gridPosition),
                ProjectileKind.Ranged,
                () =>
                {
                    _resolving = false;
                    FinishAttack(attacker, defender, weapon);
                });
        }
        else
        {
            FinishAttack(attacker, defender, weapon);
        }
    }

    void FinishAttack(Unit attacker, Unit defender, WeaponData weapon)
    {
        ExecuteAttack(attacker, defender, weapon);
        attacker.actionPoints--;
        if (stateManager.CurrentState != BattleState.Victory && stateManager.CurrentState != BattleState.Defeat)
            stateManager.TransitionTo(BattleState.UnitSelected);
    }

    void HandleStateChanged(BattleState state)
    {
        if (_isActive && state != BattleState.TargetingMode)
        {
            _isActive = false;
            highlighter.ClearHighlights();
            _attackableTiles.Clear();
            _activeWeapon = null;
        }
    }

    public CombatResult ExecuteAttack(Unit attacker, Unit defender, WeaponData weapon = null)
    {
        CombatResult result = Resolve(attacker, defender, weapon);
        return Finalize(result, attacker);
    }

    public CombatResult ApplyInstinctiveDamage(Unit attacker, Unit defender, int damage)
    {
        int finalDamage = Mathf.Max(1, damage + attacker.magicPower - defender.magicResist);
        defender.TakeDamage(finalDamage);
        CombatResult result = new CombatResult
        {
            Attacker = attacker,
            Defender = defender,
            DamageDealt = finalDamage,
            DefenderDied = !defender.isAlive,
            AttackerPosition = attacker.gridPosition,
            DefenderPosition = defender.gridPosition
        };
        return Finalize(result, attacker);
    }

    public CombatResult ApplyEnvironmentalDamage(Unit defender, int damage)
    {
        defender.TakeDamage(damage);
        CombatResult result = new CombatResult
        {
            Attacker = null,
            Defender = defender,
            DamageDealt = damage,
            DefenderDied = !defender.isAlive,
            AttackerPosition = defender.gridPosition,
            DefenderPosition = defender.gridPosition
        };
        return Finalize(result, null);
    }

    public CombatResult ApplyHeal(Unit healer, Unit target, int amount)
    {
        int finalAmount = amount + (healer != null ? healer.magicPower : 0);
        target.Heal(finalAmount);
        CombatResult result = new CombatResult
        {
            Attacker = healer,
            Defender = target,
            DamageDealt = finalAmount,
            IsHeal = true,
            DefenderDied = false,
            AttackerPosition = (healer ?? target).gridPosition,
            DefenderPosition = target.gridPosition
        };
        return Finalize(result, healer);
    }

    CombatResult Finalize(CombatResult result, Unit attacker)
    {
        OnCombatResolved?.Invoke(result);
        if (result.DefenderDied)
            HandleUnitDeath(result.Defender, attacker);
        return result;
    }

    public void HandleUnitDeath(Unit unit, Unit killer = null)
    {
        if (killer != null && killer.type == UnitType.Player && unit.type == UnitType.Enemy && unit.data.xpReward > 0)
            killer.GainXp(unit.data.xpReward, levelingCurve);

        grid.ClearOccupant(unit.gridPosition);
        unitRenderer.RemoveUnit(unit);
        turnManager.RemoveUnit(unit);

        if (!turnManager.HasAnyOfType(UnitType.Enemy))
            stateManager.TransitionTo(BattleState.Victory);
        else if (!turnManager.HasAnyOfType(UnitType.Player))
            stateManager.TransitionTo(BattleState.Defeat);
    }

    CombatResult Resolve(Unit attacker, Unit defender, WeaponData weapon)
    {
        int attackStat = attacker.attack + (weapon != null ? weapon.RollAttackBonus() : 0);
        int baseDamage = Mathf.Max(1, attackStat - defender.defense);

        float critChance = Mathf.Clamp01(baseCritChance + (attacker.luck - defender.luck) * critChancePerLuck);
        bool isCrit = UnityEngine.Random.value < critChance;
        float variance = 1f + UnityEngine.Random.Range(-damageVariance, damageVariance);
        int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * variance * (isCrit ? critMultiplier : 1f)));

        defender.TakeDamage(damage);

        return new CombatResult
        {
            Attacker = attacker,
            Defender = defender,
            DamageDealt = damage,
            IsCrit = isCrit,
            DefenderDied = !defender.isAlive,
            AttackerPosition = attacker.gridPosition,
            DefenderPosition = defender.gridPosition
        };
    }

    HashSet<Vector2Int> GetMeleeAttackableTiles(Vector2Int origin, int range)
    {
        var result = new HashSet<Vector2Int>();
        for (int dx = -range; dx <= range; dx++)
        {
            for (int dy = -range; dy <= range; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > range) continue;
                if (dx == 0 && dy == 0) continue;
                Vector2Int pos = origin + new Vector2Int(dx, dy);
                if (grid.GetTile(pos) != null)
                    result.Add(pos);
            }
        }
        return result;
    }

    HashSet<Vector2Int> GetRangedAttackableTiles(Vector2Int origin, int range)
    {
        var result = new HashSet<Vector2Int>();
        for (int dx = -range; dx <= range; dx++)
        {
            for (int dy = -range; dy <= range; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                Vector2Int pos = origin + new Vector2Int(dx, dy);
                if (grid.GetTile(pos) != null)
                    result.Add(pos);
            }
        }
        return result;
    }
}
