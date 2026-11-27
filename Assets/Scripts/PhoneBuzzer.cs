using System;
using UnityEngine;
using Oculus.Haptics;

public class BedroomPhoneBuzzer : MonoBehaviour
{
    [SerializeField] private HapticClip clip;
    private HapticClipPlayer player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = new HapticClipPlayer(clip); // once, reuse
        player.amplitude = 1f; // 0..1
        player.frequencyShift = 0.2f; // -1..1
        player.isLooping = false; // textures
        player.priority = 20; // 0 = highest
        PhoneBuzz();
    }

    private void OnEnable()
    {
        core.EventSystem.BedroomMessageArrived += PhoneBuzz;
    }
    private void OnDisable()
    {
        core.EventSystem.BedroomMessageArrived -= PhoneBuzz;
    }

    public void PhoneBuzz()
    {
        player.Play(Controller.Right);
    }
}
