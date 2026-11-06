using UnityEngine;

public class TubeMover : MonoBehaviour
{
    private Vector3 movementVector;
    private Transform spawnPoint;
    private void Start()
    {
        movementVector = new Vector3(MetroTubeSpawner.tubeSpeed, 0, 0);
    }
    void Update()
    {
        transform.position += movementVector;
    }
}
