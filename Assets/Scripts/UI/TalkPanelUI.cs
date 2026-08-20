using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TalkPanelUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject panel;
    public TMP_Text nameText;
    public Button closeButton;

    void Awake()
    {
        panel.SetActive(false);
        closeButton.onClick.AddListener(Close);
    }

    public void Open(string heroName)
    {
        nameText.text = heroName;
        panel.SetActive(true);
    }

    public void Close() => panel.SetActive(false);
}
