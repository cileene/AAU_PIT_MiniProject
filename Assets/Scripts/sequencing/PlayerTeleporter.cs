using Unity.XR.CoreUtils;
using UnityEngine;

namespace sequencing
{
    public class PlayerTeleporter : MonoBehaviour
    {
        public float flashOut = 0.25f;
        public float flashHold = 0.15f;
        public float flashIn = 0.35f;

        void OnEnable() => core.EventSystem.PlayerTeleportRequested += OnTeleportRequested;
        void OnDisable() => core.EventSystem.PlayerTeleportRequested -= OnTeleportRequested;

        void OnTeleportRequested(Transform spot, bool flash)
        {
            var fader = SceneSequencer.Instance ? SceneSequencer.Instance.Fader : null;
            if (flash && fader) fader.Flash(flashOut, flashHold, flashIn, () => Teleport(spot));
            else Teleport(spot);
        }

        public void Teleport(Transform spot)
        {
            var origin = FindAnyObjectByType<XROrigin>();
            if (!spot || !origin || !origin.Camera)
            {
                Debug.LogWarning("[Teleporter] Missing spot or PLAYER (XROrigin) in this scene.");
                return;
            }

            Vector3 forward = Vector3.ProjectOnPlane(spot.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.0001f) origin.MatchOriginUpCameraForward(Vector3.up, forward.normalized);

            Vector3 head = origin.Camera.transform.position;
            Vector3 rigPos = origin.transform.position;
            origin.transform.position = rigPos + new Vector3(spot.position.x - head.x, spot.position.y - rigPos.y, spot.position.z - head.z);

            core.EventSystem.RaisePlayerTeleported(spot);
        }
    }
}
