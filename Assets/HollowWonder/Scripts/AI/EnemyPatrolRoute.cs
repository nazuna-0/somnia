using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ordered list of patrol points. The waypoints are plain empty GameObjects that
/// are dragged into this list in the Inspector. Keeping the route in its own
/// component means several enemies could share the same route later.
/// </summary>
public class EnemyPatrolRoute : MonoBehaviour
{
    public List<Transform> waypoints = new List<Transform>();

    public int Count => waypoints.Count;

    public Vector3 GetPoint(int index)
    {
        if (Count == 0) return transform.position;

        Transform point = waypoints[Mathf.Clamp(index, 0, Count - 1)];
        return point != null ? point.position : transform.position;
    }

    public int ClosestIndex(Vector3 worldPosition)
    {
        int best = 0;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < Count; i++)
        {
            if (waypoints[i] == null) continue;

            float distance = (waypoints[i].position - worldPosition).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    /// <summary>Fills the list with this object's direct children, in order.</summary>
    [ContextMenu("Collect Child Waypoints")]
    public void CollectChildWaypoints()
    {
        waypoints.Clear();
        foreach (Transform child in transform)
            waypoints.Add(child);
    }

    void OnDrawGizmos()
    {
        if (Count == 0) return;

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        for (int i = 0; i < Count; i++)
        {
            Vector3 a = GetPoint(i);
            Vector3 b = GetPoint((i + 1) % Count);
            Gizmos.DrawLine(a, b);
            Gizmos.DrawWireSphere(a, 0.25f);

#if UNITY_EDITOR
            UnityEditor.Handles.Label(a + Vector3.up * 0.45f, "WP " + (i + 1));
#endif
        }
    }
}
