using UnityEngine;
using UnityEngine.UI;

public class PlaceholderPanelUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject panel;
    public Button closeButton;

    void Awake()
    {
        panel.SetActive(false);
        closeButton.onClick.AddListener(Close);
    }

    public void Open() => panel.SetActive(true);
    public void Close() => panel.SetActive(false);
}
