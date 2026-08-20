using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonColorFlip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image background;
    public TMP_Text label;
    public Color normalBackground = new Color(0.1f, 0.1f, 0.1f, 0.8f);
    public Color normalText = Color.white;

    Button _button;

    void Awake()
    {
        _button = GetComponent<Button>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_button.interactable) return;
        background.color = normalText;
        label.color = normalBackground;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        background.color = normalBackground;
        label.color = normalText;
    }
}
