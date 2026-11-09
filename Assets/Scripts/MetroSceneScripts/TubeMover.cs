using UnityEngine;

public class TubeMover : MonoBehaviour
{
    private Vector3 _movementVector;
    private Transform _spawnPoint;
    private void Start()
    {
        _movementVector = new Vector3(MetroTubeSpawner.TubeSpeed, 0, 0);
    }
    void LateUpdate()
    {
        transform.position += _movementVector * Time.deltaTime;
    }
}