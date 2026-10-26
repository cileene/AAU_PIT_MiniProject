using System.Collections.Generic;
using UnityEngine;

// Fills the bedroom (and the hallway behind the door) with a 3D grid of light probes.
// The room size and position are read from the "Room_Floor" object, so it fits wherever the room is.
[RequireComponent(typeof(LightProbeGroup))]
public class BedroomProbeGrid : MonoBehaviour
{
    public string floorName = "Room_Floor";
    public float wallMargin = 0.2f;                       // distance between probes and the walls
    public float spacing = 0.6f;                          // distance between probes
    public float[] heights = { 0.3f, 0.75f, 1.3f, 2.2f }; // sets probes at four different heights above the floor
    public string[] skipInside = { "Closet", "Mattress", "Bed_Frame", "Backdrop" }; // don't place probes inside these objects

    [ContextMenu("Generate Probes")]
    void Generate()
    {
        // Read the floor renderer so the probe grid follows the room's actual size and position.
        var floor = GameObject.Find(floorName);
        if (!floor || !floor.TryGetComponent(out Renderer floorRenderer))
        {
            Debug.LogError($"BedroomProbeGrid: no active object called '{floorName}' found.");
            return;
        }
        Bounds floorBounds = floorRenderer.bounds;
        float floorY = floorBounds.max.y;

        // Store the bounds of objects that should not contain probes, such as the bed and closet.
        var blockers = new List<Bounds>();
        foreach (var objectName in skipInside)
        {
            var objectToSkip = GameObject.Find(objectName);
            if (objectToSkip && objectToSkip.TryGetComponent(out Renderer objectRenderer))
            {
                blockers.Add(objectRenderer.bounds);
            }
        }

        // Generate the main bedroom grid, keeping probes away from the walls and blockers.
        var points = new List<Vector3>();
        AddGrid(points, floorBounds.min.x + wallMargin, floorBounds.max.x - wallMargin,
                 floorBounds.min.z + wallMargin, floorBounds.max.z - wallMargin, floorY, blockers);

        var hallway = GameObject.Find("Hallway");
        if (hallway && hallway.TryGetComponent(out Renderer hallwayRenderer))
        {
            // Extend the probe coverage into the hallway when the hallway exists in the scene.
            var hallwayBounds = hallwayRenderer.bounds;
            AddGrid(points, hallwayBounds.min.x + 0.25f, hallwayBounds.max.x - 0.25f,
                hallwayBounds.min.z + 0.25f, hallwayBounds.max.z - 0.25f, floorY, blockers);
        }

        var doorObject = GameObject.Find("Door_Leaf");
        if (doorObject && doorObject.TryGetComponent(out Renderer doorRenderer))
        {
            // Add probes at the doorway to improve lighting between the bedroom and hallway.
            foreach (var height in heights)
            {
                points.Add(new Vector3(doorRenderer.bounds.center.x, floorY + height, doorRenderer.bounds.center.z));
            }
        }

        // LightProbeGroup expects positions relative to its own transform, not world positions.
        for (int i = 0; i < points.Count; i++)
        {
            points[i] = transform.InverseTransformPoint(points[i]);
        }
        var group = GetComponent<LightProbeGroup>();

#if UNITY_EDITOR
        // Record and mark the change so the generated probe positions can be undone and saved in the Editor.
        // probePositions can only be set in the Editor; in player builds it is read-only.
        UnityEditor.Undo.RecordObject(group, "Generate Probes");
        group.probePositions = points.ToArray();
        UnityEditor.EditorUtility.SetDirty(group);
#endif
        Debug.Log($"BedroomProbeGrid: placed {points.Count} light probes " +
                  $"(room {floorBounds.size.x:0.0} x {floorBounds.size.z:0.0} m)");
    }

    void AddGrid(List<Vector3> points, float minX, float maxX, float minZ, float maxZ,
        float floorY, List<Bounds> blockers)
    {
        // Calculate how many samples fit along each axis while guaranteeing at least one step.
        int xSteps = Mathf.Max(1, Mathf.RoundToInt((maxX - minX) / spacing));
        int zSteps = Mathf.Max(1, Mathf.RoundToInt((maxZ - minZ) / spacing));

        // Create a probe at every grid coordinate and height, except inside a blocking object.
        for (int xStep = 0; xStep <= xSteps; xStep++)
        for (int zStep = 0; zStep <= zSteps; zStep++)
        foreach (var height in heights)
        {
            var point = new Vector3(Mathf.Lerp(minX, maxX, (float)xStep / xSteps), floorY + height,
                                    Mathf.Lerp(minZ, maxZ, (float)zStep / zSteps));

            // Skip points inside furniture or other excluded objects so probes stay in open space.
            bool insideBlocker = false;
            foreach (var blockerBounds in blockers)
            {
                if (blockerBounds.Contains(point))
                {
                    insideBlocker = true;
                    break;
                }
            }
            if (!insideBlocker) points.Add(point);
        }
    }
}