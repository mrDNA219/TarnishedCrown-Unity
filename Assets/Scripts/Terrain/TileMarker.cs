using UnityEngine;

public class TileMarker : MonoBehaviour
{
    public Tile TileData { get; private set; }

    Renderer _renderer;
    Material _originalMaterial;

    public void Initialize(Tile data)
    {
        TileData = data;
        _renderer = GetComponent<Renderer>();
        _originalMaterial = _renderer != null ? _renderer.material : null;
    }

    public void ApplyStatusMaterial(Material overrideMaterial)
    {
        if (_renderer == null || overrideMaterial == null) return;
        _renderer.material = overrideMaterial;
    }

    public void ClearStatusMaterial()
    {
        if (_renderer == null || _originalMaterial == null) return;
        _renderer.material = _originalMaterial;
    }
}
