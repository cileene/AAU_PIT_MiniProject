using System;

namespace motioncapture
{
    public static class MotionCapture
    {
        /// <summary>Write a timestamped marker next to the motion data (name, data), e.g. ("trial_start", "q07").</summary>
        public static event Action<string, string> MarkerRaised;
        public static void RaiseMarker(string name, string data = "") => MarkerRaised?.Invoke(name, data);
    }
}
