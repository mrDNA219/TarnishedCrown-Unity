using System.Collections;
using UnityEngine;

public class PanelConnector : MonoBehaviour
{
    [Header("References")]
    public BattleStateManager stateManager;
    public RectTransform fromPanel;
    public RectTransform toPanel;
    public RectTransform line;

    [Header("Settings")]
    public float thickness = 2f;
    public float drawDuration = 0.15f;

    Coroutine _draw;

    void OnEnable() => stateManager.OnStateChanged += HandleStateChanged;
    void OnDisable() => stateManager.OnStateChanged -= HandleStateChanged;

    void HandleStateChanged(BattleState state)
    {
        if (state == BattleState.UnitSelected)
        {
            if (_draw != null) StopCoroutine(_draw);
            _draw = StartCoroutine(Draw());
        }
        else
        {
            if (_draw != null) StopCoroutine(_draw);
            line.gameObject.SetActive(false);
        }
    }

    static Vector2 RightCenter(RectTransform rt)
    {
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        // corners: 0=BL 1=TL 2=TR 3=BR
        return ((Vector2)corners[2] + (Vector2)corners[3]) * 0.5f;
    }

    static Vector2 LeftCenter(RectTransform rt)
    {
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return ((Vector2)corners[0] + (Vector2)corners[1]) * 0.5f;
    }

    IEnumerator Draw()
    {
        Vector2 fromPos = RightCenter(fromPanel);
        Vector2 toPos = new Vector2(LeftCenter(toPanel).x, fromPos.y);
        Vector2 dir = toPos - fromPos;
        float totalDist = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        line.pivot = new Vector2(0f, 0.5f);
        line.position = fromPos;
        line.rotation = Quaternion.Euler(0f, 0f, angle);
        line.sizeDelta = new Vector2(0f, thickness);
        line.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < drawDuration)
        {
            elapsed += Time.deltaTime;
            line.sizeDelta = new Vector2(Mathf.Lerp(0f, totalDist, elapsed / drawDuration), thickness);
            yield return null;
        }

        line.sizeDelta = new Vector2(totalDist, thickness);
    }
}
