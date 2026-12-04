using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;

namespace motioncapture
{
    [DefaultExecutionOrder(100)]
    public class ReplayAvatar : MonoBehaviour
    {
        const int HiddenFromPlayerLayer = 31;

        Transform headMarker, eyes;

        void Start()
        {
            headMarker = Marker(PrimitiveType.Sphere, Vector3.one * 0.2f);
            var nose = Marker(PrimitiveType.Cube, new Vector3(0.2f, 0.2f, 0.75f));
            nose.SetParent(headMarker, false);
            nose.localPosition = new Vector3(0f, 0f, 0.85f);
        }

        static Transform Marker(PrimitiveType type, Vector3 scale)
        {
            var marker = GameObject.CreatePrimitive(type);
            Destroy(marker.GetComponent<Collider>());
            DontDestroyOnLoad(marker);
            marker.layer = HiddenFromPlayerLayer;
            marker.transform.localScale = scale;
            var renderer = marker.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.material.color = Color.cyan;
            return marker.transform;
        }

        void LateUpdate()
        {
            if (!eyes) FindRig();
            if (eyes) headMarker.SetPositionAndRotation(eyes.position, eyes.rotation);
        }

        void FindRig()
        {
            var origin = FindAnyObjectByType<XROrigin>();
            if (!origin) return;
            eyes = origin.Camera.transform;
            origin.Camera.cullingMask &= ~(1 << HiddenFromPlayerLayer);
        }
    }
}
