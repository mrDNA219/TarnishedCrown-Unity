using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class SelectionManager : MonoBehaviour
{
    public event Action<Vector2Int, Unit> OnTileSelected;
    public event Action<Vector2Int, Unit> OnTileHovered;

    public static Vector2Int? CurrentSelection { get; private set; }

    static readonly int HoverIntensity = Shader.PropertyToID("_HoverIntensity");

    Material _hoveredMaterial;

    void Update()
    {
        if (EventSystem.current.IsPointerOverGameObject())
        {
            ClearHover();
            return;
        }

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        TileMarker marker = null;
        if (Physics.Raycast(ray, out RaycastHit hit))
            hit.collider.TryGetComponent(out marker);

        UpdateHover(marker);

        if (!(Mouse.current?.leftButton.wasPressedThisFrame ?? false)) return;
        if (marker == null) return;

        CurrentSelection = marker.TileData.gridPosition;
        OnTileSelected?.Invoke(marker.TileData.gridPosition, marker.TileData.occupant);
    }

    void UpdateHover(TileMarker marker)
    {
        Material newMat = marker != null ? marker.GetComponent<Renderer>()?.material : null;
        if (newMat == _hoveredMaterial) return;

        if (_hoveredMaterial != null)
            _hoveredMaterial.SetFloat(HoverIntensity, 0f);

        _hoveredMaterial = newMat;

        if (_hoveredMaterial != null)
            _hoveredMaterial.SetFloat(HoverIntensity, 1f);

        OnTileHovered?.Invoke(
            marker != null ? marker.TileData.gridPosition : Vector2Int.zero,
            marker?.TileData.occupant);
    }

    void ClearHover()
    {
        if (_hoveredMaterial == null) return;
        _hoveredMaterial.SetFloat(HoverIntensity, 0f);
        _hoveredMaterial = null;
        OnTileHovered?.Invoke(Vector2Int.zero, null);
    }
}
