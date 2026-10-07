using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Lets the player open and close the curtain by grabbing and dragging the handle.
// The handle places itself at the curtain's moving edge automatically.
[RequireComponent(typeof(XRSimpleInteractable))]
public class CurtainHandle : MonoBehaviour
{
    public SkinnedMeshRenderer curtain;
    public string blendShapeName = "Open";
    [Range(0f, 1f)] public float startOpen = 1f;   // 1 = open (gathered), 0 = closed
    public float handleHeight = 1.2f;              // distance between the handle and the curtain's bottom
    public float followSmoothing = 12f;            // how tightly it follows your hand

    int shapeIndex;
    Vector3 closedEdge, openEdge;
    float currentOpenAmount, grabOffset;
    XRSimpleInteractable interactable;
    Transform hand;

    void Awake()
    {
        // Get the interaction component and find the blend shape that controls the curtain's opening.
        interactable = GetComponent<XRSimpleInteractable>();
        shapeIndex = curtain ? curtain.sharedMesh.GetBlendShapeIndex(blendShapeName) : -1;
        if (shapeIndex < 0)
        {
            // Disable the script because it cannot move the curtain without a valid blend shape.
            Debug.LogError("CurtainHandle: assign the Curtain and check it has a blend shape called '" + blendShapeName + "'.");
            enabled = false;
            return;
        }

        // Measure the handle's movement path before positioning it at the configured starting state.
        MeasureTrack();
        currentOpenAmount = startOpen;
        Apply();
    }

    void OnEnable()
    {
        // Listen for XR grab events so the handle follows the interactor only while it is held.
        interactable.selectEntered.AddListener(OnGrab);
        interactable.selectExited.AddListener(OnRelease);
    }

    void OnDisable()
    {
        // Remove the listeners to prevent callbacks after this component is disabled.
        interactable.selectEntered.RemoveListener(OnGrab);
        interactable.selectExited.RemoveListener(OnRelease);
    }

    void Update()
    {
        if (hand)
        {
            // Convert the hand's position into a 0-to-1 position along the curtain track.
            float targetOpenAmount = Mathf.Clamp01(Project(hand.position) + grabOffset);

            // Smooth the movement so the curtain follows the hand without sudden jumps.
            currentOpenAmount = Mathf.Lerp(currentOpenAmount, targetOpenAmount,
                1f - Mathf.Exp(-followSmoothing * Time.deltaTime));
        }

        // Apply the current opening amount to both the curtain mesh and the handle position.
        Apply();
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        // Track the interactor's attach point so dragging controls the curtain's opening.
        hand = args.interactorObject.GetAttachTransform(interactable);

        // Preserve the current offset so the handle does not jump when first grabbed.
        grabOffset = currentOpenAmount - Project(hand.position);
    }

    void OnRelease(SelectExitEventArgs args)
    {
        // Stop following the hand; the curtain remains at its current opening position.
        hand = null;
    }

    float Project(Vector3 handPosition)
    {
        // Find how far the hand is along the closed-to-open line, then return it as a normalized value.
        Vector3 trackVector = openEdge - closedEdge;
        return Vector3.Dot(handPosition - closedEdge, trackVector) / trackVector.sqrMagnitude;
    }

    void Apply()
    {
        // Update the blend shape and place the handle at the matching point on the measured track.
        curtain.SetBlendShapeWeight(shapeIndex, currentOpenAmount * 100f);
        transform.position = Vector3.Lerp(closedEdge, openEdge, currentOpenAmount);
    }

    // Finds the curtain's moving edge in both states by measuring the mesh.
    void MeasureTrack()
    {
        // Capture both curtain states so the handle can move between their actual mesh edges.
        float originalWeight = curtain.GetBlendShapeWeight(shapeIndex);
        Bounds closed = BakedBounds(0f), open = BakedBounds(100f);

        // Restore the original mesh state because measuring should not change the visible curtain.
        curtain.SetBlendShapeWeight(shapeIndex, originalWeight);

        // Determine whether the curtain moves along X or Z and which edge represents each state.
        bool movesAlongX = closed.size.x >= closed.size.z;
        float gatherDirection = Mathf.Sign(movesAlongX ? open.center.x - closed.center.x
                                                       : open.center.z - closed.center.z);
        float closedEdgeCoordinate = gatherDirection > 0
            ? (movesAlongX ? closed.min.x : closed.min.z)
            : (movesAlongX ? closed.max.x : closed.max.z);
        float openEdgeCoordinate = gatherDirection > 0
            ? (movesAlongX ? open.min.x : open.min.z)
            : (movesAlongX ? open.max.x : open.max.z);
        float handleY = closed.min.y + handleHeight;
        Vector3 closedCenter = closed.center;

        // Build the two world-space endpoints at the requested height for handle movement.
        closedEdge = movesAlongX
            ? new Vector3(closedEdgeCoordinate, handleY, closedCenter.z)
            : new Vector3(closedCenter.x, handleY, closedEdgeCoordinate);
        openEdge = movesAlongX
            ? new Vector3(openEdgeCoordinate, handleY, closedCenter.z)
            : new Vector3(closedCenter.x, handleY, openEdgeCoordinate);
    }

    Bounds BakedBounds(float weight)
    {
        // Temporarily set the requested blend shape state and bake the deformed skinned mesh.
        curtain.SetBlendShapeWeight(shapeIndex, weight);
        var bakedMesh = new Mesh();
        curtain.BakeMesh(bakedMesh);

        // Convert every vertex to world space so the bounds match the curtain's scene position.
        var curtainTransform = curtain.transform;
        var meshVertices = bakedMesh.vertices;
        var meshBounds = new Bounds(curtainTransform.TransformPoint(meshVertices[0]), Vector3.zero);
        foreach (var vertex in meshVertices)
            meshBounds.Encapsulate(curtainTransform.TransformPoint(vertex));

        // The baked mesh is only needed for this measurement, so release it before returning the bounds.
        Destroy(bakedMesh);
        return meshBounds;
    }
}