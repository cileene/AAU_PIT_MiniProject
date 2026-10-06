using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Lets the player open/close the curtain in VR.
// Grab the handle and drag along the track, or grab-and-release quickly to toggle.
// The handle places itself at the curtain's moving edge automatically.
[RequireComponent(typeof(XRSimpleInteractable))]
public class CurtainHandle : MonoBehaviour
{
    public SkinnedMeshRenderer curtain;
    public string blendShapeName = "Open";
    [Range(0f, 1f)] public float startOpen = 1f;   // 1 = open (gathered), 0 = closed
    public float handleHeight = 1.2f;              // metres above the curtain's bottom
    public float toggleSpeed = 1.2f;               // how fast a tap opens/closes it
    public float followSmoothing = 12f;            // how tightly it follows your hand

    int shapeIndex;
    Vector3 closedEdge, openEdge;
    float current, target, grabOffset;
    XRSimpleInteractable interactable;
    Transform hand;
    Vector3 grabStartPos;
    float grabStartTime;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        shapeIndex = curtain ? curtain.sharedMesh.GetBlendShapeIndex(blendShapeName) : -1;
        if (shapeIndex < 0)
        {
            Debug.LogError("CurtainHandle: assign the Curtain and check it has a blend shape called '" + blendShapeName + "'.");
            enabled = false;
            return;
        }
        MeasureTrack();
        current = target = startOpen;
        Apply();
    }

    void OnEnable()
    {
        interactable.selectEntered.AddListener(OnGrab);
        interactable.selectExited.AddListener(OnRelease);
    }

    void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnGrab);
        interactable.selectExited.RemoveListener(OnRelease);
    }

    // Public so buttons or other scripts can use them too.
    public void Open()   { target = 1f; }
    public void Close()  { target = 0f; }
    public void Toggle() { target = current > 0.5f ? 0f : 1f; }

    void Update()
    {
        if (hand)
        {
            target = Mathf.Clamp01(Project(hand.position) + grabOffset);
            current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));
        }
        else
        {
            current = Mathf.MoveTowards(current, target, toggleSpeed * Time.deltaTime);
        }
        Apply();
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        hand = args.interactorObject.GetAttachTransform(interactable);
        grabStartPos = hand.position;
        grabStartTime = Time.time;
        grabOffset = current - Project(hand.position);   // no jump when grabbing
    }

    void OnRelease(SelectExitEventArgs args)
    {
        bool tap = Time.time - grabStartTime < 0.35f &&
                   Vector3.Distance(hand.position, grabStartPos) < 0.05f;
        hand = null;
        if (tap) Toggle(); else target = current;
    }

    float Project(Vector3 p)
    {
        Vector3 seg = openEdge - closedEdge;
        return Vector3.Dot(p - closedEdge, seg) / seg.sqrMagnitude;
    }

    void Apply()
    {
        curtain.SetBlendShapeWeight(shapeIndex, current * 100f);
        transform.position = Vector3.Lerp(closedEdge, openEdge, current);
    }

    // Finds the curtain's moving edge in both states by measuring the mesh.
    void MeasureTrack()
    {
        float keep = curtain.GetBlendShapeWeight(shapeIndex);
        Bounds closed = BakedBounds(0f), open = BakedBounds(100f);
        curtain.SetBlendShapeWeight(shapeIndex, keep);

        bool alongX = closed.size.x >= closed.size.z;
        float gather = Mathf.Sign(alongX ? open.center.x - closed.center.x
                                         : open.center.z - closed.center.z);
        float cEdge = gather > 0 ? (alongX ? closed.min.x : closed.min.z) : (alongX ? closed.max.x : closed.max.z);
        float oEdge = gather > 0 ? (alongX ? open.min.x : open.min.z)     : (alongX ? open.max.x : open.max.z);
        float y = closed.min.y + handleHeight;
        Vector3 c = closed.center;
        closedEdge = alongX ? new Vector3(cEdge, y, c.z) : new Vector3(c.x, y, cEdge);
        openEdge   = alongX ? new Vector3(oEdge, y, c.z) : new Vector3(c.x, y, oEdge);
    }

    Bounds BakedBounds(float weight)
    {
        curtain.SetBlendShapeWeight(shapeIndex, weight);
        var m = new Mesh();
        curtain.BakeMesh(m);
        var t = curtain.transform;
        var v = m.vertices;
        var b = new Bounds(t.TransformPoint(v[0]), Vector3.zero);
        foreach (var p in v) b.Encapsulate(t.TransformPoint(p));
        Destroy(m);
        return b;
    }
}