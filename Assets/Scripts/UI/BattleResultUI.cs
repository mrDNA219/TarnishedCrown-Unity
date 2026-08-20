using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleResultUI : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;

    [Header("UI")]
    public GameObject panel;
    public TMP_Text resultText;
    public Button returnButton;

    [Header("Settings")]
    public string returnScene = "CampScene";

    [Header("Defeat Gradient")]
    public Color defeatTopColor = Color.red;
    public Color defeatBottomColor = Color.black;

    VertexGradient _victoryGradient;

    void Start()
    {
        panel.SetActive(false);
        returnButton.onClick.AddListener(() => SceneManager.LoadScene(returnScene));
        _victoryGradient = resultText.colorGradient;
    }

    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HandleStateChanged(BattleState state)
    {
        if (state == BattleState.Victory)
        {
            panel.SetActive(true);
            resultText.text = "Victory!";
            resultText.enableVertexGradient = true;
            resultText.colorGradient = _victoryGradient;
        }
        else if (state == BattleState.Defeat)
        {
            panel.SetActive(true);
            resultText.text = "Defeat!";
            resultText.enableVertexGradient = true;
            resultText.colorGradient = new VertexGradient(defeatTopColor, defeatTopColor, defeatBottomColor, defeatBottomColor);
        }
    }
}
