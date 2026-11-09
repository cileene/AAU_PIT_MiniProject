using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class MetroTubeSpawner : MonoBehaviour
{
    [FormerlySerializedAs("TubePrefab")] [SerializeField] private GameObject tubePrefab;
    private List<GameObject> _spawnedTubes = new();
    private GameObject _metroTubeParent;
    private static float _tubeLength;
    [SerializeField] private int maxTubeCount = 6;
    private Transform _spawnTransform;
    public static float TubeSpeed = 1.0f;


    void Start()
    {
        _tubeLength = tubePrefab.gameObject.GetComponent<MeshFilter>().sharedMesh.bounds.size.z * tubePrefab.gameObject.transform.localScale.z;
        _spawnTransform = transform;
        _spawnTransform.rotation = Quaternion.Euler(0, -90, 90);
        _spawnTransform.position = _spawnTransform.position - new Vector3 (_tubeLength * (maxTubeCount / 2), 0, 0);


        Transform metroSpawnPoint = _spawnTransform;
        for (int i = 0; i < maxTubeCount; i++)
        {
            metroSpawnPoint.position += new Vector3(_tubeLength, 0, 0);
            _spawnedTubes.Add(Instantiate(tubePrefab, position: metroSpawnPoint.position, rotation: metroSpawnPoint.rotation));
            _spawnedTubes[i].AddComponent<TubeMover>();
            print("Instantiated tube at:" + metroSpawnPoint.position);

        }
    }
}