using UnityEngine;

namespace interaction
{
    public class DoorOpenTrigger : MonoBehaviour
    {
        public string doorId = "BedroomDoor";
        public float openAngle = 25f;

        public bool HasOpened { get; private set; }

        HingeJoint hinge;
        Quaternion startRotation;

        void Awake()
        {
            hinge = GetComponent<HingeJoint>();
            startRotation = transform.localRotation;
        }

        void Update()
        {
            if (HasOpened) return;
            float angle = hinge ? Mathf.Abs(hinge.angle) : Quaternion.Angle(startRotation, transform.localRotation);
            if (angle >= openAngle) Open();
        }

        [ContextMenu("Open Door")]
        public void Open()
        {
            if (HasOpened) return;
            HasOpened = true;
            Debug.Log($"[Door] {Time.timeSinceLevelLoad:F1}s  '{doorId}' opened");
            core.EventSystem.RaiseDoorOpened(doorId);
        }
    }
}
