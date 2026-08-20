using TMPro;
using UnityEngine;

public class LootResultUI : MonoBehaviour
{
    [Header("References")]
    public LootGeneratorManager lootGenerator;

    [Header("UI")]
    public GameObject panel;
    public TMP_Text lootText;

    void Start() => panel.SetActive(false);

    void OnEnable() => lootGenerator.OnEngramsAwarded += HandleEngramsAwarded;
    void OnDisable() => lootGenerator.OnEngramsAwarded -= HandleEngramsAwarded;

    void HandleEngramsAwarded(int amount)
    {
        panel.SetActive(true);
        lootText.text = $"+{amount} Engrams";
    }
}
