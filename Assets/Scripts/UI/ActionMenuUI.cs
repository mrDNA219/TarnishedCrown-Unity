using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ActionMenuUI : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public MovementManager movementManager;
    public CombatManager combatManager;
    public TurnManager turnManager;
    public InstinctiveManager instinctiveManager;
    public MediumDatabase mediumDatabase;

    [Header("Main Panel")]
    public GameObject panel;
    public GameObject mainButtonsGroup;
    public Button moveButton;
    public Button meleeButton;
    public Button rangedButton;
    public Button instinctivesButton;
    public Button endTurnButton;

    [Header("Instinctives Sub-Panel")]
    public GameObject instinctivesPanel;
    public Transform instinctiveButtonContainer;
    public Button instinctiveButtonPrefab;
    public Button backButton;

    void OnEnable()
    {
        stateManager.OnStateChanged += HandleStateChanged;
        moveButton.onClick.AddListener(OnMoveClicked);
        meleeButton.onClick.AddListener(OnMeleeClicked);
        rangedButton.onClick.AddListener(OnRangedClicked);
        instinctivesButton.onClick.AddListener(OpenInstinctivesPanel);
        endTurnButton.onClick.AddListener(OnEndTurnClicked);
        backButton.onClick.AddListener(CloseInstinctivesPanel);
    }

    void OnDisable()
    {
        stateManager.OnStateChanged -= HandleStateChanged;
        moveButton.onClick.RemoveListener(OnMoveClicked);
        meleeButton.onClick.RemoveListener(OnMeleeClicked);
        rangedButton.onClick.RemoveListener(OnRangedClicked);
        instinctivesButton.onClick.RemoveListener(OpenInstinctivesPanel);
        endTurnButton.onClick.RemoveListener(OnEndTurnClicked);
        backButton.onClick.RemoveListener(CloseInstinctivesPanel);
    }

    public bool IsInstinctivesPanelOpen => panel.activeSelf && instinctivesPanel.activeSelf;

    void Update()
    {
        if (!(Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)) return;

        if (panel.activeSelf && instinctivesPanel.activeSelf)
        {
            CloseInstinctivesPanel();
            return;
        }

        BattleState state = stateManager.CurrentState;
        if (state == BattleState.MovementMode || state == BattleState.TargetingMode || state == BattleState.InstinctiveMode)
            stateManager.TransitionTo(BattleState.UnitSelected);
    }

    void OnMoveClicked() => movementManager.EnterMovementMode();
    void OnMeleeClicked() => combatManager.EnterMeleeTargetingMode();
    void OnRangedClicked() => combatManager.EnterRangedTargetingMode();
    void OnEndTurnClicked() => turnManager.EndTurn();

    void OpenInstinctivesPanel()
    {
        mainButtonsGroup.SetActive(false);
        BuildInstinctivesPanel(stateManager.ActiveUnit);
        instinctivesPanel.SetActive(true);
    }

    void CloseInstinctivesPanel()
    {
        instinctivesPanel.SetActive(false);
        mainButtonsGroup.SetActive(true);
    }

    void BuildInstinctivesPanel(Unit unit)
    {
        foreach (Transform child in instinctiveButtonContainer)
            Destroy(child.gameObject);

        if (unit == null) return;

        foreach (InstinctiveData instinctive in GetAvailableInstinctives(unit))
        {
            Button btn = Instantiate(instinctiveButtonPrefab, instinctiveButtonContainer);
            btn.GetComponentInChildren<TMP_Text>().text = instinctive.instinctiveName;
            InstinctiveData captured = instinctive;
            btn.onClick.AddListener(() =>
            {
                CloseInstinctivesPanel();
                instinctiveManager.Enter(unit, captured);
            });
        }
    }

    List<InstinctiveData> GetAvailableInstinctives(Unit unit)
    {
        var result = new List<InstinctiveData>();
        if (unit.data.instinctives != null) result.AddRange(unit.data.instinctives);
        result.AddRange(GameSession.ResolveGrantedInstinctives(unit.data.unitName, unit.data, mediumDatabase));
        return result;
    }

    void HandleStateChanged(BattleState state)
    {
        instinctivesPanel.SetActive(false);
        mainButtonsGroup.SetActive(true);

        if (state != BattleState.UnitSelected)
        {
            panel.SetActive(false);
            return;
        }

        panel.SetActive(true);

        Unit u = stateManager.ActiveUnit;
        moveButton.interactable = u != null && u.actionPoints > 0 && !u.hasMovedThisTurn;
        meleeButton.interactable = u != null && u.actionPoints > 0 && u.data.weapon != null && u.data.weapon.category == WeaponCategory.Melee;
        rangedButton.interactable = u != null && u.actionPoints > 0 && u.data.weapon != null && u.data.weapon.category == WeaponCategory.Ranged;
        instinctivesButton.interactable = u != null && u.actionPoints > 0 && GetAvailableInstinctives(u).Count > 0;
    }
}
