using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    [Header("References")]
    public UnitLoader unitLoader;
    public BattleStateManager stateManager;
    public TileStatusManager tileStatusManager;

    private List<Unit> _initiativeOrder = new();
    private int _currentIndex;

    private readonly HashSet<Unit> _playerUnitsActedThisRound = new();

    public Unit ActiveUnit => _initiativeOrder.Count > 0 ? _initiativeOrder[_currentIndex] : null;

    public IEnumerable<Unit> AllUnits() => _initiativeOrder;

    void Start()
    {
        BuildInitiativeOrder();
        BeginTurn();
    }

    void BuildInitiativeOrder()
    {
        _initiativeOrder = unitLoader.AllUnits()
            .OrderByDescending(u => u.speed)
            .ToList();
        _currentIndex = 0;
    }

    public bool HasAnyOfType(UnitType type) => _initiativeOrder.Exists(u => u.type == type);

    public void RemoveUnit(Unit unit)
    {
        int index = _initiativeOrder.IndexOf(unit);
        if (index < 0) return;
        _initiativeOrder.RemoveAt(index);
        if (index < _currentIndex)
        {
            _currentIndex--;
        } 
        if (_initiativeOrder.Count > 0)
        {
            _currentIndex = _currentIndex % _initiativeOrder.Count;
        }
    }

    public void EndTurn()
    {
        Unit finishedUnit = ActiveUnit;
        finishedUnit.ResetTurnState();

        if (finishedUnit.type == UnitType.Player)
        {
            _playerUnitsActedThisRound.Add(finishedUnit);
            int livingPlayerCount = _initiativeOrder.Count(u => u.type == UnitType.Player);
            if (_playerUnitsActedThisRound.Count >= livingPlayerCount)
            {
                tileStatusManager?.TickStatuses();
                _playerUnitsActedThisRound.Clear();
            }
        }

        _currentIndex = (_currentIndex + 1) % _initiativeOrder.Count;
        BeginTurn();
    }

    void BeginTurn()
    {
        BattleState next = ActiveUnit.type == UnitType.Enemy ? BattleState.EnemyTurn : BattleState.UnitSelected;
        stateManager.TransitionTo(next, ActiveUnit);
    }
}
