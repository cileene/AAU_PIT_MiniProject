using System.Collections;
using UnityEngine;

namespace scenes
{
    public class MetroDirector : SceneDirector
    {
        [Min(0f)] public float passengersLookAfter = 3f;
        [Min(0f)] public float sceneDuration = 45f;

        protected override IEnumerator Run()
        {
            yield return new WaitForSeconds(passengersLookAfter);
            Log("passengers look at the player");
            core.EventSystem.RaisePassengersLookedAtPlayer();

            yield return new WaitForSeconds(Mathf.Max(0f, sceneDuration - passengersLookAfter));
            Log("end");
            core.EventSystem.RaiseNextSceneRequested();
        }
    }
}
