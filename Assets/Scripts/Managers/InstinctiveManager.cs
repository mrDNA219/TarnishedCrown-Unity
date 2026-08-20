using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InstinctiveManager : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public SelectionManager selectionManager;
    public TileHighlighter highlighter;
    public MapGrid grid;
    public CombatManager combatManager;
    public MovementManager movementManager;
    public TileStatusManager tileStatusManager;
    public SpellVfxSequencer vfxSequencer;

    public InstinctiveData ActiveInstinctive => _active;
    public bool ContainsValidTile(Vector2Int pos) => _validTiles.Contains(pos);

    InstinctiveData _active;
    HashSet<Vector2Int> _validTiles = new();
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

    public void Enter(Unit unit, InstinctiveData instinctive)
    {
        if (unit == null || unit.actionPoints <= 0) return;
        _active = instinctive;
        _validTiles = BuildValidTiles(unit, instinctive);
        highlighter.ShowInstinctiveRange(_validTiles);
        stateManager.TransitionTo(BattleState.InstinctiveMode);
    }

    public HashSet<Vector2Int> GetInRangeTiles(Unit unit, InstinctiveData instinctive) =>
        BuildValidTiles(unit, instinctive);

    public IEnumerator CastForAI(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive)
    {
        if (caster == null || instinctive == null || caster.actionPoints <= 0) yield break;

        GameSession.RecordAnimaCast(caster.data.unitName, instinctive.alignment);
        ApplyImmediate(caster, targetPosition, instinctive);
        Vector2Int casterPosition = caster.gridPosition;

        bool hasImpact = HasImpactTags(instinctive);
        bool hasTileStatus = HasTileStatusTag(instinctive);

        if ((hasImpact || hasTileStatus) && vfxSequencer != null)
        {
            bool sequenceComplete = false;
            IEnumerable<Vector2Int> affectedTiles = instinctive.GetAffectedTiles(casterPosition, targetPosition);
            vfxSequencer.PlayCastSequence(caster, targetPosition, instinctive, affectedTiles, () =>
            {
                if (hasImpact) ResolveImpact(caster, targetPosition, instinctive);
                if (hasTileStatus) ApplyDeferredTileStatus(casterPosition, targetPosition, instinctive);
                sequenceComplete = true;
            });
            yield return new WaitUntil(() => sequenceComplete);
        }
        else
        {
            if (hasImpact) ResolveImpact(caster, targetPosition, instinctive);
            if (hasTileStatus) ApplyDeferredTileStatus(casterPosition, targetPosition, instinctive);
        }

        caster.actionPoints--;
    }

    void HandleTileSelected(Vector2Int position, Unit occupant)
    {
        if (stateManager.CurrentState != BattleState.InstinctiveMode || _resolving) return;

        if (!_validTiles.Contains(position))
        {
            Exit();
            return;
        }

        Unit caster = stateManager.ActiveUnit;

        bool validTarget = _active.targetType switch
        {
            TargetType.Self => position == caster.gridPosition,
            TargetType.Enemy => occupant != null && occupant.type != caster.type && occupant.isAlive,
            TargetType.Ally => occupant != null && occupant.type == caster.type && occupant.isAlive,
            TargetType.EmptyTile => occupant == null && (grid.GetTile(position)?.isWalkable ?? false),
            TargetType.Ground => grid.GetTile(position)?.isWalkable ?? false,
            _ => false
        };

        if (!validTarget) return;

        InstinctiveData instinctive = _active;
        Unit target = occupant;
        Vector2Int targetPosition = position;

        GameSession.RecordAnimaCast(caster.data.unitName, instinctive.alignment);

        highlighter.ClearHighlights();
        _validTiles.Clear();
        _active = null;

        ApplyImmediate(caster, targetPosition, instinctive);
        Vector2Int casterPosition = caster.gridPosition;

        bool hasImpact = HasImpactTags(instinctive)
            && (instinctive.targetingProfile == TargetingProfile.Area || target != null);
        bool hasTileStatus = HasTileStatusTag(instinctive);

        if ((hasImpact || hasTileStatus) && vfxSequencer != null)
        {
            _resolving = true;
            IEnumerable<Vector2Int> affectedTiles = instinctive.GetAffectedTiles(casterPosition, targetPosition);
            vfxSequencer.PlayCastSequence(caster, targetPosition, instinctive, affectedTiles, () =>
            {
                _resolving = false;
                if (hasImpact) ResolveImpact(caster, targetPosition, instinctive);
                if (hasTileStatus) ApplyDeferredTileStatus(casterPosition, targetPosition, instinctive);
                caster.actionPoints--;
                stateManager.TransitionTo(BattleState.UnitSelected);
            });
        }
        else
        {
            if (hasImpact) ResolveImpact(caster, targetPosition, instinctive);
            if (hasTileStatus) ApplyDeferredTileStatus(casterPosition, targetPosition, instinctive);
            caster.actionPoints--;
            stateManager.TransitionTo(BattleState.UnitSelected);
        }
    }

    void HandleStateChanged(BattleState state)
    {
        if (_active != null && state != BattleState.InstinctiveMode)
        {
            highlighter.ClearHighlights();
            _validTiles.Clear();
            _active = null;
        }

        if (state == BattleState.Victory || state == BattleState.Defeat)
            _resolving = false;
    }

    void Exit()
    {
        highlighter.ClearHighlights();
        _validTiles.Clear();
        _active = null;
        stateManager.TransitionTo(BattleState.UnitSelected);
    }

    void ApplyImmediate(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive)
    {
        if ((instinctive.tags & InstinctiveTag.Taunt) != 0)
        {
            foreach (Vector2Int pos in instinctive.GetAffectedTiles(caster.gridPosition, targetPosition))
            {
                Tile tile = grid.GetTile(pos);
                if (tile?.occupant != null && tile.occupant.type != caster.type && tile.occupant.isAlive)
                {
                    tile.occupant.forcedTarget = caster;
                    tile.occupant.forcedTargetTurns = instinctive.tauntDuration;
                }
            }
        }

        if ((instinctive.tags & InstinctiveTag.Movement) != 0)
        {
            movementManager.TeleportUnit(caster, targetPosition);
        }

        if ((instinctive.tags & InstinctiveTag.BonusActionPoints) != 0)
        {
            foreach (Vector2Int pos in instinctive.GetAffectedTiles(caster.gridPosition, targetPosition))
            {
                Unit occupant = grid.GetTile(pos)?.occupant;
                if (occupant == null || !occupant.isAlive || occupant.type != caster.type) continue;
                occupant.ApplyStatusEffect(new StatusEffect("Bonus AP", StatusEffectKind.BonusActionPoints, instinctive.apBonus, instinctive.apBonusDuration));
            }
        }
    }

    void ApplyOffensive(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive)
    {
        foreach (Vector2Int pos in instinctive.GetAffectedTiles(caster.gridPosition, targetPosition))
        {
            Unit occupant = grid.GetTile(pos)?.occupant;
            if (occupant == null || !occupant.isAlive || occupant.type == caster.type) continue;

            combatManager.ApplyInstinctiveDamage(caster, occupant, instinctive.RollDamage());
        }
    }

    void ApplyHeal(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive)
    {
        foreach (Vector2Int pos in instinctive.GetAffectedTiles(caster.gridPosition, targetPosition))
        {
            Unit occupant = grid.GetTile(pos)?.occupant;
            if (occupant == null || !occupant.isAlive || occupant.type != caster.type) continue;

            combatManager.ApplyHeal(caster, occupant, instinctive.healAmount);
        }
    }

    bool HasImpactTags(InstinctiveData instinctive) =>
        (instinctive.tags & (InstinctiveTag.Offensive | InstinctiveTag.Heal)) != 0;

    bool HasTileStatusTag(InstinctiveData instinctive) =>
        (instinctive.tags & InstinctiveTag.TileStatus) != 0;

    void ResolveImpact(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive)
    {
        if ((instinctive.tags & InstinctiveTag.Offensive) != 0)
            ApplyOffensive(caster, targetPosition, instinctive);
        if ((instinctive.tags & InstinctiveTag.Heal) != 0)
            ApplyHeal(caster, targetPosition, instinctive);
    }

    void ApplyDeferredTileStatus(Vector2Int casterPosition, Vector2Int targetPosition, InstinctiveData instinctive)
    {
        foreach (Vector2Int pos in instinctive.GetAffectedTiles(casterPosition, targetPosition))
            tileStatusManager?.ApplyStatus(pos, instinctive.tileStatus, instinctive.tileStatusDuration);
    }

    HashSet<Vector2Int> BuildValidTiles(Unit unit, InstinctiveData instinctive)
    {
        //self always targets caster
        if (instinctive.targetType == TargetType.Self)
            return new HashSet<Vector2Int> { unit.gridPosition };

        var tiles = new HashSet<Vector2Int>();

        for (int dx = -instinctive.range; dx <= instinctive.range; dx++)
        {
            for (int dy = -instinctive.range; dy <= instinctive.range; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > instinctive.range) continue;

                Vector2Int pos = unit.gridPosition + new Vector2Int(dx, dy);
                if (grid.GetTile(pos) != null)
                    tiles.Add(pos);
            }
        }
        return tiles;
    }
}
