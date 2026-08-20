using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class PauseMenuUI : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public ActionMenuUI actionMenuUI;
    public GameObject panel;
    public Button resumeButton;
    public Button quitButton;
    public string quitScene = "MainMenu";

    bool _isOpen;

    void Awake()
    {
        resumeButton.onClick.AddListener(Close);
        quitButton.onClick.AddListener(() =>
        {
            GameSession.Save();
            SceneManager.LoadScene(quitScene);
        });
        panel.SetActive(false);
    }

    void Update()
    {
        if (!(Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)) return;

        if (_isOpen)
        {
            Close();
            return;
        }

        BattleState state = stateManager.CurrentState;
        if (state == BattleState.MovementMode || state == BattleState.TargetingMode || state == BattleState.InstinctiveMode) return;
        if (actionMenuUI != null && actionMenuUI.IsInstinctivesPanelOpen) return;

        Open();
    }

    void Open()
    {
        _isOpen = true;
        panel.SetActive(true);
    }

    void Close()
    {
        _isOpen = false;
        panel.SetActive(false);
    }
}
