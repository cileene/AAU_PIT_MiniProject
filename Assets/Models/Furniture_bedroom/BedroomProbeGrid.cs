using System.Collections.Generic;
using UnityEngine;

// Fills the bedroom (and the hallway behind the door) with a 3D grid of light probes.
// The room size and position are read from the "Room_Floor" object, so it fits wherever the room is.
// Usage: put this on a Light Probe Group, then right-click the component > Generate Probes.
[RequireComponent(typeof(LightProbeGroup))]
public class BedroomProbeGrid : MonoBehaviour
{
    public string floorName = "Room_Floor";
    public float wallMargin = 0.2f;                       // keep probes this far from the walls
    public float spacing = 0.6f;                          // metres between probes
    public float[] heights = { 0.3f, 0.75f, 1.3f, 2.2f }; // above the floor
    public string[] skipInside = { "Closet", "Mattress", "Bed_Frame", "Backdrop" };

    [ContextMenu("Generate Probes")]
    void Generate()
    {
        var floor = GameObject.Find(floorName);
        if (!floor || !floor.TryGetComponent(out Renderer fr))
        {
            Debug.LogError($"BedroomProbeGrid: no active object called '{floorName}' found.");
            return;
        }
        Bounds fb = fr.bounds;
        float floorY = fb.max.y;

        var blockers = new List<Bounds>();
        foreach (var n in skipInside)
        {
            var go = GameObject.Find(n);
            if (go && go.TryGetComponent(out Renderer r)) blockers.Add(r.bounds);
        }

        var pts = new List<Vector3>();
        AddGrid(pts, fb.min.x + wallMargin, fb.max.x - wallMargin,
                     fb.min.z + wallMargin, fb.max.z - wallMargin, floorY, blockers);

        var hall = GameObject.Find("Hallway");
        if (hall && hall.TryGetComponent(out Renderer h))
        {
            var b = h.bounds;
            AddGrid(pts, b.min.x + 0.25f, b.max.x - 0.25f, b.min.z + 0.25f, b.max.z - 0.25f, floorY, blockers);
        }

        var door = GameObject.Find("Door_Leaf");
        if (door && door.TryGetComponent(out Renderer d))
            foreach (var y in heights) pts.Add(new Vector3(d.bounds.center.x, floorY + y, d.bounds.center.z));

        for (int i = 0; i < pts.Count; i++) pts[i] = transform.InverseTransformPoint(pts[i]);
        var group = GetComponent<LightProbeGroup>();
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(group, "Generate Probes");
#endif
        group.probePositions = pts.ToArray();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(group);
#endif
        Debug.Log($"BedroomProbeGrid: placed {pts.Count} light probes " +
                  $"(room {fb.size.x:0.0} x {fb.size.z:0.0} m)");
    }

    void AddGrid(List<Vector3> pts, float x0, float x1, float z0, float z1, float floorY, List<Bounds> blockers)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / spacing));
        int nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / spacing));
        for (int i = 0; i <= nx; i++)
        for (int k = 0; k <= nz; k++)
        foreach (var y in heights)
        {
            var p = new Vector3(Mathf.Lerp(x0, x1, (float)i / nx), floorY + y,
                                Mathf.Lerp(z0, z1, (float)k / nz));
            bool inside = false;
            foreach (var b in blockers) if (b.Contains(p)) { inside = true; break; }
            if (!inside) pts.Add(p);
        }
    }
}