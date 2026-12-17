using UnityEngine;

public static class Utility {

    /// <summary>高さを無視した距離</summary>
    public static float HorizontalDistance(Vector3 from, Vector3 to) {
        from.y = 0;
        to.y = 0;
        return Vector3.Distance(from, to);
    }
}