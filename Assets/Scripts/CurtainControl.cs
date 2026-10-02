using UnityEngine;

[ExecuteAlways]
public class CurtainControl : MonoBehaviour
{
    [Range(0f, 1f)] public float open = 1f;
    SkinnedMeshRenderer smr; int idx;

    void OnEnable()
    {
        smr = GetComponent<SkinnedMeshRenderer>();
        idx = smr.sharedMesh.GetBlendShapeIndex("Open");
        if (idx < 0) idx = 0;
    }

    void Update() => smr.SetBlendShapeWeight(idx, open * 100f);
}