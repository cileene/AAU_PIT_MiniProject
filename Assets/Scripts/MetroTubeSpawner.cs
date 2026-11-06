using System.Collections.Generic;
using UnityEngine;

public class MetroTubeSpawner : MonoBehaviour
{
    [SerializeField] private GameObject TubePrefab;
    private List<GameObject> spawnedTubes = new();
    private GameObject metroTubeParent;
    private static float tubeLength;
    [SerializeField] private int maxTubeCount = 6;
    private Transform spawnTransform;
    public static float tubeSpeed = 1.0f;


    void Start()
    {
        tubeLength = TubePrefab.gameObject.GetComponent<MeshFilter>().sharedMesh.bounds.size.z * TubePrefab.gameObject.transform.localScale.z;
        spawnTransform = transform;
        spawnTransform.rotation = Quaternion.Euler(0, -90, 90);
        spawnTransform.position = spawnTransform.position - new Vector3 (tubeLength * (maxTubeCount / 2), 0, 0);


        Transform metroSpawnPoint = spawnTransform;
        for (int i = 0; i < maxTubeCount; i++)
        {
            metroSpawnPoint.position += new Vector3(tubeLength, 0, 0);
            spawnedTubes.Add(Instantiate(TubePrefab, position: metroSpawnPoint.position, rotation: metroSpawnPoint.rotation));
            spawnedTubes[i].AddComponent<TubeMover>();
            print("Instantiated tube at:" + metroSpawnPoint.position);

        }
    }
}
