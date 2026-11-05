using System.Collections;
using UnityEngine;

namespace scenes
{
    public class ToiletDirector : SceneDirector
    {
        public string exitDoorId = "ToiletExit";
        [Min(0f)] public float startleAfter = 0.3f;
        [Min(0f)] public float endAfter = 5f;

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
            StartCoroutine(Exit());
        }

        IEnumerator Exit()
        {
            yield return new WaitForSeconds(startleAfter);
            Log("women startled");
            core.EventSystem.RaiseWomenStartled();

            yield return new WaitForSeconds(endAfter);
            Log("end");
            core.EventSystem.RaiseExperienceEndRequested();
        }
    }
}
