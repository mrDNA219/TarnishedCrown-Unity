using UnityEngine;

public class UnitMarker : MonoBehaviour
{
    public Unit LinkedUnit { get; private set; }

    public void Initialize(Unit unit)
    {
        LinkedUnit = unit;
    }
}
