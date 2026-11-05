namespace scenes
{
    public class BedroomDirector : SceneDirector
    {
        public string exitDoorId = "BedroomDoor";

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
