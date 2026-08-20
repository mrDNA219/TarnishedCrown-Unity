using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public UnitRenderer unitRenderer;
    public MovementManager movementManager;
    public BattleStateManager stateManager;
    public TurnManager turnManager;
    public CombatManager combatManager;
    public InstinctiveManager instinctiveManager;

    [Header("Timing")]
    public float preTurnDelay = 0.4f;
    public float preAttackDelay = 0.3f;

    const int MaxActionsPerTurn = 10; // safety guard only; loop normally exits via _actionTaken == false

    bool _actionTaken;

    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HandleStateChanged(BattleState state)
    {
        if (state == BattleState.EnemyTurn)
            StartCoroutine(TakeTurn(stateManager.ActiveUnit));
    }

    int GetWeaponRange(Unit unit) => unit.data.weapon?.range ?? 0;

    IEnumerator TakeTurn(Unit unit)
    {
        yield return new WaitForSeconds(preTurnDelay);

        EnemyArchetype archetype = unit.data.aiProfile != null ? unit.data.aiProfile.archetype : EnemyArchetype.Melee;

        int actions = 0;
        while (unit.actionPoints > 0 && actions < MaxActionsPerTurn)
        {
            actions++;
            _actionTaken = false;
            switch (archetype)
            {
                case EnemyArchetype.Ranged:
                    yield return StartCoroutine(RangedAction(unit));
                    break;
                case EnemyArchetype.Support:
                    yield return StartCoroutine(SupportAction(unit));
                    break;
                default:
                    yield return StartCoroutine(MeleeAction(unit));
                    break;
            }
            if (!_actionTaken) break; 
        }

        unit.actionPoints = 0; 
        if (stateManager.CurrentState != BattleState.Victory && stateManager.CurrentState != BattleState.Defeat)
            turnManager.EndTurn();
    }

    IEnumerator MeleeAction(Unit unit)
    {
        Unit target = SelectTarget(unit);
        if (target == null) yield break;

        WeaponData weapon = unit.data.weapon;
        if (weapon == null) yield break;

        if (InRange(unit.gridPosition, target.gridPosition, weapon.range))
        {
            yield return new WaitForSeconds(preAttackDelay);
            combatManager.ExecuteAttack(unit, target, weapon);
            unit.actionPoints--;
            _actionTaken = true;
            yield break;
        }

        Vector2Int? movePos = FindMinMovementToAttack(unit, target, weapon.range) ?? ClosestReachableTile(unit, target.gridPosition);
        if (movePos.HasValue)
            yield return StartCoroutine(TryMoveTo(unit, movePos.Value));
    }

    IEnumerator RangedAction(Unit unit)
    {
        WeaponData weapon = unit.data.weapon;
        if (weapon == null) yield break;

        Unit target = SelectTarget(unit);
        if (target == null) yield break;

        bool inRange = InRange(unit.gridPosition, target.gridPosition, weapon.range);
        Unit nearestThreat = NearestThreat(unit);
        bool threatened = nearestThreat != null &&
            Manhattan(unit.gridPosition, nearestThreat.gridPosition) <= ThreatRange(nearestThreat) + RetreatBuffer(unit);

        if (inRange && !threatened)
        {
            yield return new WaitForSeconds(preAttackDelay);
            combatManager.ExecuteAttack(unit, target, weapon);
            unit.actionPoints--;
            _actionTaken = true;
            yield break;
        }

        if (threatened)
        {
            Vector2Int? kitePos = FindKitePosition(unit, nearestThreat, weapon.range);
            if (kitePos.HasValue)
            {
                yield return StartCoroutine(TryMoveTo(unit, kitePos.Value));
                if (_actionTaken) yield break;
            }

            if (inRange) 
            {
                yield return new WaitForSeconds(preAttackDelay);
                combatManager.ExecuteAttack(unit, target, weapon);
                unit.actionPoints--;
                _actionTaken = true;
                yield break;
            }
        }

        Vector2Int? strikePos = FindMinMovementToAttack(unit, target, weapon.range) ?? ClosestReachableTile(unit, target.gridPosition);
        if (strikePos.HasValue)
            yield return StartCoroutine(TryMoveTo(unit, strikePos.Value));
    }

    IEnumerator SupportAction(Unit unit)
    {
        InstinctiveData heal = unit.data.instinctives?.FirstOrDefault(i => i != null && (i.tags & InstinctiveTag.Heal) != 0);
        Unit ally = heal != null ? SelectHealTarget(unit, heal) : null;

        if (ally != null)
        {
            HashSet<Vector2Int> inRangeTiles = instinctiveManager.GetInRangeTiles(unit, heal);
            if (inRangeTiles.Contains(ally.gridPosition))
            {
                yield return StartCoroutine(instinctiveManager.CastForAI(unit, ally.gridPosition, heal));
                _actionTaken = true;
                yield break;
            }

            Vector2Int? approach = FindMinMovementToAttack(unit, ally, heal.range);
            if (approach.HasValue)
            {
                yield return StartCoroutine(TryMoveTo(unit, approach.Value));
                if (_actionTaken) yield break;
            }
        }

        Unit nearestThreat = NearestThreat(unit);
        if (nearestThreat != null)
        {
            bool threatened = Manhattan(unit.gridPosition, nearestThreat.gridPosition) <= ThreatRange(nearestThreat) + RetreatBuffer(unit);
            if (threatened)
            {
                Vector2Int? kitePos = FindKitePosition(unit, nearestThreat, GetWeaponRange(unit));
                if (kitePos.HasValue)
                {
                    yield return StartCoroutine(TryMoveTo(unit, kitePos.Value));
                    if (_actionTaken) yield break;
                }
            }
        }

        Unit attackTarget = SelectTarget(unit);
        WeaponData weapon = unit.data.weapon;
        if (attackTarget == null || weapon == null) yield break;

        if (InRange(unit.gridPosition, attackTarget.gridPosition, weapon.range))
        {
            yield return new WaitForSeconds(preAttackDelay);
            combatManager.ExecuteAttack(unit, attackTarget, weapon);
            unit.actionPoints--;
            _actionTaken = true;
            yield break;
        }

        Vector2Int? strikePos = FindMinMovementToAttack(unit, attackTarget, weapon.range) ?? ClosestReachableTile(unit, attackTarget.gridPosition);
        if (strikePos.HasValue)
            yield return StartCoroutine(TryMoveTo(unit, strikePos.Value));
    }

    Unit SelectTarget(Unit self)
    {
        if (self.forcedTarget != null && self.forcedTarget.isAlive)
            return self.forcedTarget;

        Unit best = null;
        float bestPriority = float.MinValue;
        foreach (Tile tile in grid.AllTiles())
        {
            Unit u = tile.occupant;
            if (u == null || u.type != UnitType.Player || !u.isAlive) continue;
            float p = (u.attack + u.defense + u.speed + u.moveRange + (u.data.weapon?.range ?? 0)) / (float)u.currentHp;
            if (p > bestPriority)
            {
                bestPriority = p;
                best = u;
            }
        }
        return best;
    }

    Unit SelectHealTarget(Unit self, InstinctiveData heal)
    {
        int thresholdPercent = self.data.aiProfile != null ? self.data.aiProfile.healThresholdPercent : 50;
        Unit best = null;
        float bestPct = float.MaxValue;
        foreach (Tile tile in grid.AllTiles())
        {
            Unit u = tile.occupant;
            if (u == null || u.type != self.type || !u.isAlive) continue;
            float pct = 100f * u.currentHp / u.maxHp;
            if (pct <= thresholdPercent && pct < bestPct)
            {
                bestPct = pct;
                best = u;
            }
        }
        return best;
    }

    Unit NearestThreat(Unit self)
    {
        Unit nearest = null;
        int bestDist = int.MaxValue;
        foreach (Tile tile in grid.AllTiles())
        {
            Unit u = tile.occupant;
            if (u == null || u.type == self.type || !u.isAlive) continue;
            int d = Manhattan(self.gridPosition, u.gridPosition);
            if (d < bestDist)
            {
                bestDist = d;
                nearest = u;
            }
        }
        return nearest;
    }

    int ThreatRange(Unit threat) =>
        threat.data.weapon != null && threat.data.weapon.category == WeaponCategory.Melee
            ? threat.data.weapon.range
            : 0;
    int RetreatBuffer(Unit unit) => unit.data.aiProfile != null ? unit.data.aiProfile.retreatBuffer : 0;

    Vector2Int? FindKitePosition(Unit unit, Unit threat, int selfRange)
    {
        var reachable = Pathfinder.GetReachableTiles(grid, unit.gridPosition, unit.moveRange, unit.type, movementManager.tileStatusEffectManager?.database);
        var candidates = new List<Vector2Int>(reachable.Keys) { unit.gridPosition };

        int safeDistance = ThreatRange(threat) + RetreatBuffer(unit) + 1;
        List<Vector2Int> safeTiles = candidates.Where(pos => Manhattan(pos, threat.gridPosition) >= safeDistance).ToList();
        IEnumerable<Vector2Int> pool = safeTiles.Count > 0 ? safeTiles : candidates;

        Vector2Int best = pool
            .OrderByDescending(pos => Manhattan(pos, threat.gridPosition))
            .ThenBy(pos => selfRange > 0 ? Mathf.Abs(Manhattan(pos, threat.gridPosition) - selfRange) : 0)
            .First();

        int currentDist = Manhattan(unit.gridPosition, threat.gridPosition);
        if (best == unit.gridPosition || Manhattan(best, threat.gridPosition) <= currentDist) return null;
        return best;
    }

    Vector2Int? FindMinMovementToAttack(Unit unit, Unit target, int range)
    {
        var strikeZone = StrikeZone(target.gridPosition, range);
        var costMap = Pathfinder.GetReachableTiles(grid, unit.gridPosition, unit.moveRange, unit.type, movementManager.tileStatusEffectManager?.database);

        Vector2Int? best = null;
        int bestCost = int.MaxValue;
        foreach (Vector2Int pos in strikeZone)
        {
            if (costMap.TryGetValue(pos, out int cost) && cost < bestCost)
            {
                bestCost = cost;
                best = pos;
            }
        }
        return best;
    }

    Vector2Int? ClosestReachableTile(Unit unit, Vector2Int targetPos)
    {
        var costMap = Pathfinder.GetReachableTiles(grid, unit.gridPosition, unit.moveRange, unit.type, movementManager.tileStatusEffectManager?.database);
        if (costMap.Count == 0) return null;

        Vector2Int best = costMap.Keys.OrderBy(pos => Manhattan(pos, targetPos)).First();
        return Manhattan(best, targetPos) < Manhattan(unit.gridPosition, targetPos) ? best : (Vector2Int?)null;
    }

    IEnumerator TryMoveTo(Unit unit, Vector2Int destination)
    {
        if (unit.hasMovedThisTurn || destination == unit.gridPosition) yield break;
        yield return StartCoroutine(movementManager.ExecuteMove(unit, destination));
        _actionTaken = true;
    }

    HashSet<Vector2Int> StrikeZone(Vector2Int center, int range)
    {
        var zone = new HashSet<Vector2Int>();
        for (int dx = -range; dx <= range; dx++)
        {
            for (int dy = -range; dy <= range; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > range) continue;
                if (dx == 0 && dy == 0) continue;
                Vector2Int pos = center + new Vector2Int(dx, dy);
                Tile tile = grid.GetTile(pos);
                if (tile != null && tile.isWalkable && tile.occupant == null)
                    zone.Add(pos);
            }
        }
        return zone;
    }

    bool InRange(Vector2Int a, Vector2Int b, int range) =>
        Manhattan(a, b) <= range;

    int Manhattan(Vector2Int a, Vector2Int b) =>
        Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
}
