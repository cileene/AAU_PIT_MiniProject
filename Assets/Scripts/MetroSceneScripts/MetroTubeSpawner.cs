using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class MetroTubeSpawner : MonoBehaviour
{
    [SerializeField] private GameObject tubePrefab;
    private List<GameObject> _spawnedTubes = new();
    private GameObject _metroTubeParent;
    private static float _tubeLength;
    private Vector3 _tubeSpacing;
    
    [SerializeField] private int maxTubeCount = 6;
    private Transform _spawnTransform;
    public static readonly float TubeSpeed = 10f;
    private float _entireTunnelLength;
    private Vector3 _tunnelWrapPoint;



    private void SpawnInitialMetros()
    {
        Transform initialMetroSpawnPoint = _spawnTransform;
        for (int i = 0; i < maxTubeCount; i++)
        {
            print("initialMetroSpawnPoint: " + initialMetroSpawnPoint.position);
            _spawnedTubes.Add(Instantiate(tubePrefab, position: initialMetroSpawnPoint.position, rotation: initialMetroSpawnPoint.rotation));
            print("Instantiated tube at:" + initialMetroSpawnPoint.position);
            initialMetroSpawnPoint.position -= _tubeSpacing;
        }
    }
    void Start()
    {
        _tubeLength = tubePrefab.gameObject.GetComponent<MeshFilter>().sharedMesh.bounds.size.z * tubePrefab.gameObject.transform.localScale.z;
        _entireTunnelLength = _tubeLength * maxTubeCount;
        _tubeSpacing = new Vector3(_tubeLength, 0, 0);
        
        _spawnTransform = transform;
        _spawnTransform.rotation = Quaternion.Euler(0, -90, 90);
        _spawnTransform.position = new Vector3 (_spawnTransform.position.x - (_entireTunnelLength / 2),
                                                _spawnTransform.position.y, 
                                                _spawnTransform.position.z);

        _tunnelWrapPoint = transform.position += new Vector3(_entireTunnelLength, 0, 0);
        print("entire tunnel length" + new Vector3( _entireTunnelLength, 0, 0));
        print("tunnel wrap" + _tunnelWrapPoint);
        print("spawn transform" + _spawnTransform.position);

        SpawnInitialMetros();
    }

    void Update()
    {
        if (_spawnedTubes[0].transform.position.x > _tunnelWrapPoint.x && _spawnedTubes.Count > 1)
        {
            var firstMetro = _spawnedTubes[0];
            var lastMetro = _spawnedTubes.Last();
            firstMetro.transform.position = lastMetro.transform.position - _tubeSpacing;
            _spawnedTubes.RemoveAt(0);
            print("moved metro to" + firstMetro.transform.position);
            _spawnedTubes.Add(firstMetro);
        }
    }
}