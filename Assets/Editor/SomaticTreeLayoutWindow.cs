using UnityEditor;
using UnityEngine;

//drag nodes onto background
//flips Y for IMGUI
public class SomaticTreeLayoutWindow : EditorWindow
{
    const float IconSize = 32f;

    UnitData _hero;
    float _scale = 1f;
    SomaticNodeData _dragging;

    [MenuItem("Tactics/Somatic Tree Layout")]
    public static void Open() => GetWindow<SomaticTreeLayoutWindow>("Somatic Tree Layout");

    void OnGUI()
    {
        _hero = (UnitData)EditorGUILayout.ObjectField("Hero", _hero, typeof(UnitData), false);
        _scale = EditorGUILayout.Slider("Scale", _scale, 0.25f, 2f);

        if (_hero == null || _hero.somaticTree == null || _hero.somaticTree.Length == 0)
        {
            EditorGUILayout.HelpBox("Pick a hero with somatic nodes to lay out.", MessageType.Info);
            return;
        }

        Rect canvasRect = GUILayoutUtility.GetRect(position.width, position.height - 60);
        Vector2 center = canvasRect.center;

        if (Event.current.type == EventType.Repaint)
            DrawBackground(canvasRect, center);

        HandleNodeInput(canvasRect, center);
        DrawNodes(center);

        Repaint();
    }

    void DrawBackground(Rect canvasRect, Vector2 center)
    {
        EditorGUI.DrawRect(canvasRect, new Color(0.1f, 0.1f, 0.1f));

        Sprite background = _hero.somaticTreeBackground;
        if (background == null) return;

        Rect texRect = background.textureRect;
        Texture2D tex = background.texture;
        Rect bgRect = new Rect(
            center.x - texRect.width * _scale * 0.5f,
            center.y - texRect.height * _scale * 0.5f,
            texRect.width * _scale,
            texRect.height * _scale);

        GUI.DrawTextureWithTexCoords(bgRect, tex,
            new Rect(texRect.x / tex.width, texRect.y / tex.height, texRect.width / tex.width, texRect.height / tex.height));
    }

    //placeholder marker, no real art
    void DrawNodes(Vector2 center)
    {
        foreach (SomaticNodeData node in _hero.somaticTree)
        {
            if (node == null) continue;

            Vector2 screenPos = ToScreenPos(node.treePosition, center);
            Rect iconRect = new Rect(screenPos.x - IconSize / 2f, screenPos.y - IconSize / 2f, IconSize, IconSize);

            EditorGUI.DrawRect(iconRect, new Color(0.9f, 0.8f, 0.4f, 0.8f));
            GUI.Label(new Rect(iconRect.x - 20, iconRect.yMax, IconSize + 40, 16), node.nodeName, EditorStyles.miniLabel);
        }
    }

    void HandleNodeInput(Rect canvasRect, Vector2 center)
    {
        Event e = Event.current;

        if (e.type == EventType.MouseDown && canvasRect.Contains(e.mousePosition))
        {
            foreach (SomaticNodeData node in _hero.somaticTree)
            {
                if (node == null) continue;
                if (Vector2.Distance(e.mousePosition, ToScreenPos(node.treePosition, center)) <= IconSize / 2f)
                {
                    _dragging = node;
                    e.Use();
                    break;
                }
            }
        }
        else if (e.type == EventType.MouseDrag && _dragging != null)
        {
            Undo.RecordObject(_dragging, "Move Somatic Node");
            _dragging.treePosition += new Vector2(e.delta.x, -e.delta.y) / _scale;
            EditorUtility.SetDirty(_dragging);
            e.Use();
        }
        else if (e.type == EventType.MouseUp && _dragging != null)
        {
            _dragging = null;
            e.Use();
        }
    }

    Vector2 ToScreenPos(Vector2 treePosition, Vector2 center) =>
        center + new Vector2(treePosition.x, -treePosition.y) * _scale;
}
