using UnityEngine;

public class MirrorScript : MonoBehaviour
{
    [SerializeField] private Transform playerCamera; // Drag your player camera here

    void LateUpdate()
    {
        if (playerCamera != null)
        {
            // Makes this camera rotate to point its forward vector directly at the player camera
            transform.LookAt(playerCamera);
        }
    }
}
