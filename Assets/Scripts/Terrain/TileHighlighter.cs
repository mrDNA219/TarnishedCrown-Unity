using System.Collections.Generic;
using UnityEngine;

public class TileHighlighter : MonoBehaviour
{
    static readonly int HighlightIntensity = Shader.PropertyToID("_HighlightIntensity");
    static readonly int HighlightColor = Shader.PropertyToID("_HighlightColor");
    static readonly int HighlightInteriorColor = Shader.PropertyToID("_HighlightInteriorColor");

    [Header("References")]
    public MapRenderer mapRenderer;

    [Header("Colors")]
    public Color movementColor = new Color(0.2f, 0.5f, 1.0f, 1f);
    public Color attackColor = new Color(1.0f, 0.2f, 0.2f, 1f);
    public Color rangedColor = new Color(1.0f, 0.6f, 0.1f, 1f);
    public Color instinctiveColor = new Color(0.8f, 0.8f, 0.0f, 1f);
    public Color aoePreviewColor = new Color(1.0f, 0.45f, 0.0f, 1f);

    readonly List<Material> _highlighted = new();

    readonly List<Vector2Int> _aoePreviewTiles = new();

    public void ShowReachable(IEnumerable<Vector2Int> tiles) => Show(tiles, movementColor);
    public void ShowAttackable(IEnumerable<Vector2Int> tiles) => Show(tiles, attackColor);
    public void ShowRangedAttackable(IEnumerable<Vector2Int> tiles) => Show(tiles, rangedColor);
    public void ShowInstinctiveRange(IEnumerable<Vector2Int> tiles) => Show(tiles, instinctiveColor);

    void Show(IEnumerable<Vector2Int> tiles, Color color)
    {
        ClearHighlights();
        foreach (Vector2Int pos in tiles)
        {
            TileMarker marker = mapRenderer.GetMarker(pos);
            if (marker == null) continue;
            Renderer rend = marker.GetComponent<Renderer>();
            if (rend == null) continue;
            Material mat = rend.material;
            mat.SetFloat(HighlightIntensity, 1f);
            mat.SetColor(HighlightColor, color);
            mat.SetColor(HighlightInteriorColor, color);
            _highlighted.Add(mat);
        }
    }

    public void ClearHighlights()
    {
        foreach (Material mat in _highlighted)
        {
            if (mat != null)
                mat.SetFloat(HighlightIntensity, 0f);
        }
        _highlighted.Clear();
        ClearAoEPreview();
    }

    public void ShowAoEPreview(IEnumerable<Vector2Int> tiles)
    {
        ClearAoEPreview();
        foreach (Vector2Int pos in tiles)
        {
            TileMarker marker = mapRenderer.GetMarker(pos);
            Renderer rend = marker != null ? marker.GetComponent<Renderer>() : null;
            if (rend == null) continue;

            Material mat = rend.material;
            mat.SetFloat(HighlightIntensity, 1f);
            mat.SetColor(HighlightColor, aoePreviewColor);
            mat.SetColor(HighlightInteriorColor, aoePreviewColor);
            _aoePreviewTiles.Add(pos);
        }
    }

    public void ClearAoEPreview()
    {
        foreach (Vector2Int pos in _aoePreviewTiles)
        {
            TileMarker marker = mapRenderer.GetMarker(pos);
            Renderer rend = marker != null ? marker.GetComponent<Renderer>() : null;
            if (rend == null) continue;

            Material mat = rend.material;
            if (_highlighted.Contains(mat))
            {
                mat.SetColor(HighlightColor, instinctiveColor);
                mat.SetColor(HighlightInteriorColor, instinctiveColor);
            }
            else
            {
                mat.SetFloat(HighlightIntensity, 0f);
            }
        }
        _aoePreviewTiles.Clear();
    }
}
