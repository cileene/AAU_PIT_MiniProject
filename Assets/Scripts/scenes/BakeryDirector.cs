using System.Collections;
using UnityEngine;

namespace scenes
{
    public class BakeryDirector : SceneDirector
    {
        [Tooltip("Spots to step forward to, in order. The last one is the front of the queue. The blue arrow should point at the counter.")]
        public Transform[] queueSpots;
        [Min(0f)] public float waitPerSpot = 12f;
        [Min(0f)] public float misgenderAfter = 2f;
        [Min(0f)] public float stareAfter = 2f;
        [Min(0f)] public float endAfter = 6f;

        protected override IEnumerator Run()
        {
            for (int i = 0; i < queueSpots.Length; i++)
            {
                yield return new WaitForSeconds(waitPerSpot);
                Log($"queue step {i + 1}/{queueSpots.Length}");
                core.EventSystem.RaisePlayerTeleportRequested(queueSpots[i], true);
                core.EventSystem.RaiseQueueAdvanced(i + 1);
            }
            Log("at the counter");
            core.EventSystem.RaisePlayerReachedCounter();

            yield return new WaitForSeconds(misgenderAfter);
            Log("misgendered");
            core.EventSystem.RaisePlayerMisgendered();

            yield return new WaitForSeconds(stareAfter);
            Log("everyone stares");
            core.EventSystem.RaiseCustomersStared();

            yield return new WaitForSeconds(endAfter);
            Log("end");
            core.EventSystem.RaiseNextSceneRequested();
        }
    }
}
