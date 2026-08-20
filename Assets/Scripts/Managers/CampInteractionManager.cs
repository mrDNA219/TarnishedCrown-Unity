using System;
using UnityEngine;

public class CampInteractionManager : MonoBehaviour
{
    [Header("References")]
    public CampUnitLoader unitLoader;

    public Unit NearbyTalkTarget { get; private set; }
    public event Action<Unit> OnNearbyTalkTargetChanged;

    void Update()
    {
        Unit found = FindNearbyTalkTarget();
        if (found != NearbyTalkTarget)
        {
            NearbyTalkTarget = found;
            OnNearbyTalkTargetChanged?.Invoke(NearbyTalkTarget);
        }
    }

    Unit FindNearbyTalkTarget()
    {
        Unit tarnished = unitLoader.Tarnished;
        if (tarnished == null) return null;

        foreach (Unit standee in unitLoader.Standees)
        {
            Vector2Int delta = standee.gridPosition - tarnished.gridPosition;
            if (Mathf.Abs(delta.x) + Mathf.Abs(delta.y) == 1)
                return standee;
        }
        return null;
    }
}
