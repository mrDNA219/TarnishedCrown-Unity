using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum BattleState { BattleIdle, UnitSelected, MovementMode, TargetingMode, InstinctiveMode, EnemyTurn, Victory, Defeat }

public class BattleStateManager : MonoBehaviour
{
    public static BattleStateManager Instance { get; private set; }

    [Header("References")]
    public SelectionManager selectionManager;

    public BattleState CurrentState { get; private set; } = BattleState.BattleIdle;
    public Unit ActiveUnit { get; private set; }
    public Unit InspectedUnit { get; private set; }
    public bool ShowAllHealthBars { get; private set; }


    public event Action<BattleState> OnStateChanged;
    public event Action<Unit> OnUnitInspected;
    public event Action<bool> OnShowAllHealthBarsChanged;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        selectionManager.OnTileHovered += HandleTileHovered;
    }

    void OnDisable()
    {
        selectionManager.OnTileHovered -= HandleTileHovered;
    }

    void Update()
    {
        bool altHeld = Keyboard.current?.altKey.isPressed ?? false;
        if (altHeld == ShowAllHealthBars) return;

        ShowAllHealthBars = altHeld;
        OnShowAllHealthBarsChanged?.Invoke(ShowAllHealthBars);
    }

    public void TransitionTo(BattleState newState, Unit unit = null)
    {
        if (unit != null){
            ActiveUnit = unit;
        }
        CurrentState = newState;
        OnStateChanged?.Invoke(newState);
    }

    void HandleTileHovered(Vector2Int position, Unit occupant)
    {
        InspectedUnit = occupant;
        OnUnitInspected?.Invoke(occupant);
    }
}
