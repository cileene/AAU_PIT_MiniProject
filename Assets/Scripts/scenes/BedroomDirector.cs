using System.Collections;
using UnityEngine;

namespace scenes
{
    public class BedroomDirector : SceneDirector
    {
        public string exitDoorId = "BedroomDoor";
        
        [Min(0f)] public float messageArivesAfter = 5f;

        protected override IEnumerator Run()
        {
            yield return new WaitForSeconds(messageArivesAfter);
            Log("message arrived");
            core.EventSystem.RaiseBedroomMessageArrived();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            core.EventSystem.DoorOpened += OnDoorOpened;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            core.EventSystem.DoorOpened -= OnDoorOpened;
        }

        void OnDoorOpened(string doorId)
        {
            if (doorId != exitDoorId) return;
            Log("left the bedroom");
            core.EventSystem.RaiseNextSceneRequested();
        }
    }
}
