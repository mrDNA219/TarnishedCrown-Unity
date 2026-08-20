using UnityEngine;

public class PlumbobIndicator : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public UnitRenderer unitRenderer;
    public Transform diamond;

    [Header("Settings")]
    public float baseHeight = 1.5f;
    public float bobAmplitude = 0.15f;
    public float bobSpeed = 2f;
    public float rotateSpeed = 90f;

    static readonly Quaternion BaseShape = Quaternion.FromToRotation(
        new Vector3(1f, -1f, 1f).normalized, Vector3.down);
    float _spinY;
    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HideDiamond()
    {
        if (diamond == null) return;
        diamond.SetParent(transform, false);
        diamond.gameObject.SetActive(false);
    }

    void HandleStateChanged(BattleState state)
    {
        bool visible = state == BattleState.UnitSelected
            || state == BattleState.MovementMode
            || state == BattleState.TargetingMode
            || state == BattleState.InstinctiveMode;

        if (!visible) { HideDiamond(); return; }

        Unit unit = stateManager.ActiveUnit;
        if (unit == null) { HideDiamond(); return; }

        GameObject unitGO = unitRenderer.GetUnitGameObject(unit);
        if (unitGO == null) { HideDiamond(); return; }

        diamond.SetParent(unitGO.transform, false);
        diamond.localPosition = Vector3.up * baseHeight;
        diamond.gameObject.SetActive(true);
    }

    void Update()
    {
        if (diamond == null || !diamond.gameObject.activeSelf) return;
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        diamond.localPosition = new Vector3(0f, baseHeight + bob, 0f);
        _spinY = (_spinY + rotateSpeed * Time.deltaTime) % 360f;
        diamond.localRotation = Quaternion.Euler(0f, _spinY, 0f) * BaseShape;
    }
}
