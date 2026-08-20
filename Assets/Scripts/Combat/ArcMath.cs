using UnityEngine;

public static class ArcMath
{
    public static Vector3 ControlPoint(Vector3 from, Vector3 to, float heightScale)
    {
        float dist = Vector3.Distance(from, to);
        return (from + to) * 0.5f + Vector3.up * dist * heightScale;
    }

    public static Vector3 Evaluate(Vector3 from, Vector3 to, Vector3 ctrl, float t)
    {
        float u = 1f - t;
        return u * u * from + 2f * u * t * ctrl + t * t * to;
    }

    public static Vector3 Evaluate(Vector3 from, Vector3 to, float heightScale, float t)
    {
        return Evaluate(from, to, ControlPoint(from, to, heightScale), t);
    }
}
