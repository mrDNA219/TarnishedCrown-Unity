using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CampActionMenuUI : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public MovementManager movementManager;
    public CampInteractionManager interactionManager;

    [Header("Panel")]
    public GameObject panel;
    public Button moveButton;
    public Button talkButton;
    public Button overworldButton;
    public Button partyUpgradesButton;
    public Button startBattleButton;

    [Header("Sub-panels")]
    public TalkPanelUI talkPanel;
    public PlaceholderPanelUI overworldPanel;
    public PartyUpgradesUI partyUpgradesPanel;

    void OnEnable()
    {
        stateManager.OnStateChanged += HandleStateChanged;
        interactionManager.OnNearbyTalkTargetChanged += HandleNearbyTalkTargetChanged;
        moveButton.onClick.AddListener(OnMoveClicked);
        talkButton.onClick.AddListener(OnTalkClicked);
        overworldButton.onClick.AddListener(overworldPanel.Open);
        partyUpgradesButton.onClick.AddListener(partyUpgradesPanel.Open);
        startBattleButton.onClick.AddListener(OnStartBattleClicked);
    }

    void OnDisable()
    {
        stateManager.OnStateChanged -= HandleStateChanged;
        interactionManager.OnNearbyTalkTargetChanged -= HandleNearbyTalkTargetChanged;
        moveButton.onClick.RemoveListener(OnMoveClicked);
        talkButton.onClick.RemoveListener(OnTalkClicked);
        overworldButton.onClick.RemoveListener(overworldPanel.Open);
        partyUpgradesButton.onClick.RemoveListener(partyUpgradesPanel.Open);
        startBattleButton.onClick.RemoveListener(OnStartBattleClicked);
    }

    void Update()
    {
        if (!(Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)) return;

        if (stateManager.CurrentState == BattleState.MovementMode)
            stateManager.TransitionTo(BattleState.UnitSelected);
    }

    void OnMoveClicked() => movementManager.EnterMovementMode();

    void OnStartBattleClicked()
    {
        GameSession.Save();
        SceneManager.LoadScene("BattleScene");
    }

    void OnTalkClicked()
    {
        Unit target = interactionManager.NearbyTalkTarget;
        if (target != null) talkPanel.Open(target.data.unitName);
    }

    void HandleStateChanged(BattleState state)
    {
        panel.SetActive(state == BattleState.UnitSelected);

        Unit u = stateManager.ActiveUnit;
        moveButton.interactable = u != null;
        UpdateTalkInteractable();
    }

    void HandleNearbyTalkTargetChanged(Unit target) => UpdateTalkInteractable();

    void UpdateTalkInteractable() =>
        talkButton.interactable = stateManager.CurrentState == BattleState.UnitSelected
            && interactionManager.NearbyTalkTarget != null;
}
