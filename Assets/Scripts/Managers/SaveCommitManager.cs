using UnityEngine;

public class SaveCommitManager : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public TurnManager turnManager;

    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HandleStateChanged(BattleState state)
    {
        if (state != BattleState.Victory) return;

        GameSession.CommitBattleResults(turnManager.AllUnits());
        GameSession.Save();
    }
}
