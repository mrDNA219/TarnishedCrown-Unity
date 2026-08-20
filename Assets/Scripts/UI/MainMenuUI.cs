using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button startButton;
    public Button quitButton;
    public Button resetSaveButton;

    void Awake()
    {
        GameSession.Load();
        startButton.onClick.AddListener(StartGame);
        quitButton.onClick.AddListener(QuitGame);
        if (resetSaveButton != null)
            resetSaveButton.onClick.AddListener(ResetSaveAndStart);
    }

    void StartGame() => SceneManager.LoadScene("CampScene");

    void ResetSaveAndStart()
    {
        GameSession.ResetSave();
        SceneManager.LoadScene("CampScene");
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
