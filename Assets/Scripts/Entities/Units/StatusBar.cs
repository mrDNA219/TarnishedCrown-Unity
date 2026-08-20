using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class StatusBar : MonoBehaviour
{
    [Header("References")]
    public Image fill;

    private Unit _unit;
    bool _isInspected;
    bool _showAll;

    public void Initialize(Unit unit)
    {
        _unit = unit;
        _unit.OnHpChanged += HandleHpChange;
        BattleStateManager.Instance.OnUnitInspected += HandleUnitInspected;
        BattleStateManager.Instance.OnShowAllHealthBarsChanged += HandleShowAllChanged;
        _showAll = BattleStateManager.Instance.ShowAllHealthBars;
        HandleHpChange(_unit.currentHp);
        UpdateVisibility();
        ForceTopmostRenderQueue();
    }

    void ForceTopmostRenderQueue()
    {
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
        {
            Material instanced = new Material(graphic.material) { renderQueue = (int)RenderQueue.Overlay };
            graphic.material = instanced;
        }
    }

    void OnDestroy()
    {
        if (_unit != null)
            _unit.OnHpChanged -= HandleHpChange;
        if (BattleStateManager.Instance != null)
        {
            BattleStateManager.Instance.OnUnitInspected -= HandleUnitInspected;
            BattleStateManager.Instance.OnShowAllHealthBarsChanged -= HandleShowAllChanged;
        }
    }

    void LateUpdate()
    {
        transform.rotation = Camera.main.transform.rotation;
    }

    void HandleHpChange(int currentHp)
    {
        fill.fillAmount = (float)currentHp / _unit.maxHp;
    }

    void HandleUnitInspected(Unit inspectedUnit)
    {
        _isInspected = inspectedUnit == _unit;
        UpdateVisibility();
    }

    void HandleShowAllChanged(bool showAll)
    {
        _showAll = showAll;
        UpdateVisibility();
    }

    void UpdateVisibility() => gameObject.SetActive(_isInspected || _showAll);
}
