using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TargetingLineRenderer : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public SelectionManager selectionManager;
    public CombatManager combatManager;
    public InstinctiveManager instinctiveManager;
    public MapGrid grid;
    public TileHighlighter highlighter;

    [Header("Arc")]
    public int arcResolution = 24;
    public float archHeightScale = 0.5f;

    static readonly int ColorProp = Shader.PropertyToID("_Color");
    static readonly int LineWidthProp = Shader.PropertyToID("_LineWidth");
    static readonly int MeleeColorProp = Shader.PropertyToID("_MeleeColor");
    static readonly int RangedColorProp = Shader.PropertyToID("_RangedColor");
    static readonly int InstinctiveColorProp = Shader.PropertyToID("_InstinctiveColor");

    LineRenderer _line;
    Material _mat;
    Vector3[] _arcPoints;

    void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.positionCount = arcResolution;
        _arcPoints = new Vector3[arcResolution];

        float width = _line.sharedMaterial != null
            ? _line.sharedMaterial.GetFloat(LineWidthProp)
            : 0.3f;
        _line.startWidth = width;
        _line.endWidth = width;

        _line.useWorldSpace = true;
        _line.textureMode = LineTextureMode.Stretch;
        _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _line.receiveShadows = false;
        _line.sortingOrder = 100;
        _line.enabled = false;
    }

    void OnEnable()
    {
        selectionManager.OnTileHovered += HandleHover;
        stateManager.OnStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        selectionManager.OnTileHovered -= HandleHover;
        stateManager.OnStateChanged -= HandleStateChanged;
    }

    void HandleStateChanged(BattleState state)
    {
        if (_mat == null) _mat = _line.material;

        if (state == BattleState.TargetingMode)
        {
            _mat.SetColor(ColorProp, PaletteColor(combatManager.ActiveWeapon));
            return;
        }

        if (state == BattleState.InstinctiveMode)
        {
            _mat.SetColor(ColorProp, _line.sharedMaterial.GetColor(InstinctiveColorProp));
            return;
        }

        _line.enabled = false;
    }

    void HandleHover(Vector2Int position, Unit occupant)
    {
        if (stateManager.CurrentState == BattleState.TargetingMode)
        {
            HandleCombatHover(position, occupant);
            return;
        }

        if (stateManager.CurrentState == BattleState.InstinctiveMode)
        {
            HandleInstinctiveHover(position, occupant);
            return;
        }

        highlighter.ClearAoEPreview();
        _line.enabled = false;
    }

    void HandleCombatHover(Vector2Int position, Unit occupant)
    {
        highlighter.ClearAoEPreview();

        Unit attacker = stateManager.ActiveUnit;
        if (occupant == null || occupant.type == attacker.type)
        {
            _line.enabled = false;
            return;
        }

        SetArc(grid.TileWorldPos(attacker.gridPosition), grid.TileWorldPos(position));
        _line.enabled = true;
    }

    void HandleInstinctiveHover(Vector2Int position, Unit occupant)
    {
        Unit caster = stateManager.ActiveUnit;
        InstinctiveData instinctive = instinctiveManager.ActiveInstinctive;
        if (instinctive == null) { highlighter.ClearAoEPreview(); _line.enabled = false; return; }

        bool validHover = instinctive.targetType switch
        {
            TargetType.Self => position == caster.gridPosition,
            TargetType.Enemy => occupant != null && occupant.type != caster.type && occupant.isAlive,
            TargetType.Ally => occupant != null && occupant.type == caster.type && occupant.isAlive,
            TargetType.EmptyTile => occupant == null && instinctiveManager.ContainsValidTile(position),
            TargetType.Ground => instinctiveManager.ContainsValidTile(position),
            _ => false
        };

        if (!validHover)
        {
            highlighter.ClearAoEPreview();
            _line.enabled = false;
            return;
        }

        if (instinctive.targetingProfile == TargetingProfile.Area || instinctive.targetingProfile == TargetingProfile.Line)
            highlighter.ShowAoEPreview(instinctive.GetAffectedTiles(caster.gridPosition, position));
        else
            highlighter.ClearAoEPreview();

        SetArc(grid.TileWorldPos(caster.gridPosition), grid.TileWorldPos(position));
        _line.enabled = true;
    }

    void SetArc(Vector3 from, Vector3 to)
    {
        Vector3 ctrl = ArcMath.ControlPoint(from, to, archHeightScale);

        for (int i = 0; i < arcResolution; i++)
        {
            float t = i / (float)(arcResolution - 1);
            _arcPoints[i] = ArcMath.Evaluate(from, to, ctrl, t);
        }
        _line.SetPositions(_arcPoints);
    }

    Color PaletteColor(WeaponData weapon)
    {
        int prop = weapon?.category switch
        {
            WeaponCategory.Melee => MeleeColorProp,
            WeaponCategory.Ranged => RangedColorProp,
            _ => MeleeColorProp
        };
        return _line.sharedMaterial.GetColor(prop);
    }
}
