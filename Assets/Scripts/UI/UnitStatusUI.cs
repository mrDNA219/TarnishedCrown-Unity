using System.Linq;
using TMPro;
using UnityEngine;

public class UnitStatusUI : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public GameObject panel;
    public LevelingCurve levelingCurve;
    public TileStatusEffectManager tileStatusEffectManager;

    [Header("Fields")]
    public TMP_Text nameText;
    public TMP_Text levelText;
    public TMP_Text xpText;
    public TMP_Text hpText;
    public TMP_Text apText;
    public TMP_Text statusText;

    Unit _trackedUnit;

    void OnEnable()
    {
        stateManager.OnStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        stateManager.OnStateChanged -= HandleStateChanged;
        Untrack();
    }

    void HandleStateChanged(BattleState state)
    {
        bool visible = state == BattleState.UnitSelected
            || state == BattleState.MovementMode
            || state == BattleState.TargetingMode
            || state == BattleState.InstinctiveMode;

        panel.SetActive(visible);

        if (!visible) { Untrack(); return; }

        Unit active = stateManager.ActiveUnit;
        if (active == _trackedUnit) return;

        Untrack();
        _trackedUnit = active;
        if (_trackedUnit == null) return;

        _trackedUnit.OnHpChanged += HandleHpChanged;
        _trackedUnit.OnActionPointsChanged += HandleApChanged;
        _trackedUnit.OnXpChanged += HandleXpChanged;
        _trackedUnit.OnTileStatusChanged += RefreshStatus;
        Refresh();
    }

    void Untrack()
    {
        if (_trackedUnit == null) return;
        _trackedUnit.OnHpChanged -= HandleHpChanged;
        _trackedUnit.OnActionPointsChanged -= HandleApChanged;
        _trackedUnit.OnXpChanged -= HandleXpChanged;
        _trackedUnit.OnTileStatusChanged -= RefreshStatus;
        _trackedUnit = null;
    }

    void HandleHpChanged(int hp)
    {
        hpText.text = $"{hp} / {_trackedUnit.maxHp}";
    }

    void HandleApChanged(int ap)
    {
        apText.text = $"{ap} / {_trackedUnit.data.maxActionPoints}";
    }

    void HandleXpChanged(int xp)
    {
        levelText.text = $"lvl. {_trackedUnit.level}";
        int xpToNext = levelingCurve != null ? levelingCurve.XpRequiredForLevel(_trackedUnit.level + 1) : 0;
        xpText.text = $"XP: {xp} / {xpToNext}";
    }

    void Refresh()
    {
        if (_trackedUnit == null) return;
        nameText.text = _trackedUnit.data.unitName;
        HandleHpChanged(_trackedUnit.currentHp);
        HandleApChanged(_trackedUnit.actionPoints);
        HandleXpChanged(_trackedUnit.currentXp);
        RefreshStatus();
    }

    void RefreshStatus()
    {
        var labels = _trackedUnit.statusEffects.Select(s => s.effectName).ToList();

        TileStatusEffectData tileEffect = tileStatusEffectManager?.GetActiveEffectFor(_trackedUnit);
        if (tileEffect != null)
            labels.Add(tileEffect.status.ToString());

        statusText.text = labels.Count == 0 ? "—" : string.Join(", ", labels);
    }
}
