using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class SomaticTreePanelUI : MonoBehaviour
{
    [Header("Tree")]
    public Image backgroundImage;
    [FormerlySerializedAs("somaticButtonContainer")] public RectTransform nodeContainer;
    [FormerlySerializedAs("somaticButtonPrefab")] public Button nodeButtonPrefab;
    public Transform connectorContainer;
    public Image connectorLinePrefab;

    [Header("Medium Inventory")]
    public Transform mediumInventoryContainer;
    public Button mediumInventoryButtonPrefab;

    Unit _hero;
    MediumDatabase _database;
    Action _onChanged;
    SomaticNodeData _selectedNode;

    public void Show(Unit hero, MediumDatabase database, Action onChanged)
    {
        _hero = hero;
        _database = database;
        _onChanged = onChanged;
        _selectedNode = null;
        Refresh();
    }

    public void Refresh()
    {
        foreach (Transform child in nodeContainer)
            Destroy(child.gameObject);
        foreach (Transform child in connectorContainer)
            Destroy(child.gameObject);

        if (_hero?.data.somaticTree == null)
        {
            BuildMediumInventory();
            return;
        }

        if (backgroundImage != null)
            backgroundImage.sprite = _hero.data.somaticTreeBackground;

        HeroSaveEntry entry = GameSession.GetOrCreateHero(_hero.data.unitName);

        foreach (SomaticNodeData node in _hero.data.somaticTree)
        {
            if (node.prerequisites == null) continue;
            foreach (SomaticNodeData prereq in node.prerequisites)
                DrawConnector(node.treePosition, prereq.treePosition);
        }

        foreach (SomaticNodeData node in _hero.data.somaticTree)
        {
            bool unlocked = entry.unlockedNodeIds.Contains(node.nodeId);
            bool prereqsMet = node.prerequisites == null
                || node.prerequisites.All(p => entry.unlockedNodeIds.Contains(p.nodeId));
            string mediumId = entry.nodeSockets.Find(s => s.nodeId == node.nodeId)?.mediumId;
            bool socketed = !string.IsNullOrEmpty(mediumId);

            Button btn = Instantiate(nodeButtonPrefab, nodeContainer);
            btn.GetComponent<RectTransform>().anchoredPosition3D = new Vector3(node.treePosition.x, node.treePosition.y, 0f);

            //icon shows only when socketed
            MediumData socketedMedium = socketed ? _database.GetById(mediumId) : null;
            Image icon = btn.GetComponentsInChildren<Image>(true).FirstOrDefault(img => img.name == "Icon");
            if (icon != null)
            {
                icon.sprite = socketedMedium?.icon;
                icon.enabled = socketedMedium?.icon != null;
            }

            TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = !unlocked ? $"{node.nodeName}\n{node.pointCost} pt(s)"
                    : socketed ? $"{node.nodeName}\n(socketed)"
                    : node == _selectedNode ? $"{node.nodeName}\n(selecting...)"
                    : $"{node.nodeName}\n(empty)";
            }

            btn.interactable = unlocked || prereqsMet;

            SomaticNodeData captured = node;
            btn.onClick.AddListener(() => OnNodeClicked(captured));
        }

        BuildMediumInventory();
    }

    void OnNodeClicked(SomaticNodeData node)
    {
        HeroSaveEntry entry = GameSession.GetOrCreateHero(_hero.data.unitName);
        bool unlocked = entry.unlockedNodeIds.Contains(node.nodeId);
        bool justUnlocked = false;

        if (!unlocked)
        {
            if (!GameSession.TryUnlockSomaticNode(_hero.data.unitName, node)) return;
            justUnlocked = true;
        }

        string mediumId = entry.nodeSockets.Find(s => s.nodeId == node.nodeId)?.mediumId;
        if (!string.IsNullOrEmpty(mediumId))
        {
            GameSession.UnsocketMedium(_hero.data.unitName, node.nodeId);
            _selectedNode = null;
            Refresh();
            _onChanged?.Invoke();
            return;
        }

        _selectedNode = _selectedNode == node ? null : node;
        Refresh();
        if (justUnlocked) _onChanged?.Invoke();
    }

    void BuildMediumInventory()
    {
        foreach (Transform child in mediumInventoryContainer)
            Destroy(child.gameObject);

        if (_selectedNode == null) return;

        foreach (var (medium, quantity) in GameSession.GetMediumInventory(_database, _hero.data))
        {
            Button btn = Instantiate(mediumInventoryButtonPrefab, mediumInventoryContainer);
            btn.GetComponent<RectTransform>().anchoredPosition3D = Vector3.zero;
            btn.GetComponentInChildren<TMP_Text>().text = $"{medium.mediumName} x{quantity}";

            SomaticNodeData targetNode = _selectedNode;
            MediumData captured = medium;
            btn.onClick.AddListener(() =>
            {
                GameSession.SocketMedium(_hero.data.unitName, targetNode.nodeId, captured.mediumId);
                _selectedNode = null;
                Refresh();
                _onChanged?.Invoke();
            });
        }
    }

    void DrawConnector(Vector2 from, Vector2 to)
    {
        if (connectorContainer == null || connectorLinePrefab == null) return;

        Image line = Instantiate(connectorLinePrefab, connectorContainer);
        RectTransform rt = line.rectTransform;
        Vector2 delta = to - from;

        Vector2 mid = from + delta * 0.5f;
        rt.anchoredPosition3D = new Vector3(mid.x, mid.y, 0f);
        rt.sizeDelta = new Vector2(delta.magnitude, rt.sizeDelta.y);
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }
}
