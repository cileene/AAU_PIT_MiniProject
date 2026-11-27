using UnityEngine;
using Oculus.Haptics;

public class BedroomPhoneHaptics : MonoBehaviour
{
    [SerializeField] private HapticClip clip;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        var player = new HapticClipPlayer(clip); // once, reuse
        player.amplitude = 0.8f; // 0..1
        player.frequencyShift = 0.2f; // -1..1
        player.isLooping = true; // textures
        player.priority = 20; // 0 = highest
        player.Play(Controller.Right);
    }

}
