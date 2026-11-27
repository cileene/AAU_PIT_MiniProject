using System;
using UnityEngine;

namespace core
{
    public static class EventSystem
    {
        /// <summary>A scene finished loading, the player is on its PlayerSpawn and the fade-in has begun (sceneName).</summary>
        public static event Action<string> SceneStarted;
        public static void RaiseSceneStarted(string sceneName) => SceneStarted?.Invoke(sceneName);

        /// <summary>The current scene is about to fade out and unload (sceneName).</summary>
        public static event Action<string> SceneEnding;
        public static void RaiseSceneEnding(string sceneName) => SceneEnding?.Invoke(sceneName);

        /// <summary>A scene's director is done; fade to white and load the next scene in the sequence.</summary>
        public static event Action NextSceneRequested;
        public static void RaiseNextSceneRequested() => NextSceneRequested?.Invoke();

        /// <summary>The last beat is done; fade to white and end the experience.</summary>
        public static event Action ExperienceEndRequested;
        public static void RaiseExperienceEndRequested() => ExperienceEndRequested?.Invoke();

        /// <summary>The view is fully white after the final scene.</summary>
        public static event Action ExperienceEnded;
        public static void RaiseExperienceEnded() => ExperienceEnded?.Invoke();

        /// <summary>Move the player's head onto a spot, facing its forward direction (spot, flash = hide the move behind a quick white flash).</summary>
        public static event Action<Transform, bool> PlayerTeleportRequested;
        public static void RaisePlayerTeleportRequested(Transform spot, bool flash) => PlayerTeleportRequested?.Invoke(spot, flash);

        /// <summary>The player was moved onto a spot (spot).</summary>
        public static event Action<Transform> PlayerTeleported;
        public static void RaisePlayerTeleported(Transform spot) => PlayerTeleported?.Invoke(spot);

        /// <summary>A door swung past its open angle (doorId).</summary>
        public static event Action<string> DoorOpened;
        public static void RaiseDoorOpened(string doorId) => DoorOpened?.Invoke(doorId);

        /// <summary>The passengers turn to look at the player.</summary>
        public static event Action PassengersLookedAtPlayer;
        public static void RaisePassengersLookedAtPlayer() => PassengersLookedAtPlayer?.Invoke();

        /// <summary>The player stepped forward in the bakery queue (spotIndex, 1 = first step forward).</summary>
        public static event Action<int> QueueAdvanced;
        public static void RaiseQueueAdvanced(int spotIndex) => QueueAdvanced?.Invoke(spotIndex);

        /// <summary>The player is at the front of the queue, facing the shopkeeper.</summary>
        public static event Action PlayerReachedCounter;
        public static void RaisePlayerReachedCounter() => PlayerReachedCounter?.Invoke();
        
        /// <summary>A message arrived on the player's phone.</summary>
        public static event Action BedroomMessageArrived;
        public static void RaiseBedroomMessageArrived() => BedroomMessageArrived?.Invoke();

        /// <summary>The shopkeeper says "Hvad kan jeg gøre for dem Hr?".</summary>
        public static event Action PlayerMisgendered;
        public static void RaisePlayerMisgendered() => PlayerMisgendered?.Invoke();

        /// <summary>Everyone in the bakery stares at the player (the awkward silence).</summary>
        public static event Action CustomersStared;
        public static void RaiseCustomersStared() => CustomersStared?.Invoke();

        /// <summary>The women queueing outside are startled by the player coming out.</summary>
        public static event Action WomenStartled;
        public static void RaiseWomenStartled() => WomenStartled?.Invoke();
    }
}
