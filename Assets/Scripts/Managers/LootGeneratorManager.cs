using System;
using UnityEngine;

public class LootGeneratorManager : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public BattleSetup battleSetup;

    [Header("Engram Reward")]
    public float engramsPerBudgetPoint = 1f;

    public event Action<int> OnEngramsAwarded;
    public int LastEngramsAwarded { get; private set; }

    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HandleStateChanged(BattleState state)
    {
        if (state != BattleState.Victory) return;

        int reward = RollEngramReward(battleSetup.EncounterBudget, engramsPerBudgetPoint);
        LastEngramsAwarded = reward;
        GameSession.AddEngrams(reward);
        GameSession.Save();
        OnEngramsAwarded?.Invoke(reward);
    }

    public static int RollEngramReward(int encounterBudget, float engramsPerBudgetPoint) =>
        Mathf.Max(0, Mathf.RoundToInt(encounterBudget * engramsPerBudgetPoint));
}
