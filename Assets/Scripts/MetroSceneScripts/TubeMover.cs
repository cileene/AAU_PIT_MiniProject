using UnityEngine;

public class TubeMover : MonoBehaviour
{
    private Vector3 _movementVector;
    private void Start()
    {
        _movementVector = new Vector3(FindAnyObjectByType<MetroTubeSpawner>().tubeSpeed, 0, 0);
    }
    void LateUpdate()
    {
        transform.position += _movementVector * Time.deltaTime;
    }
}