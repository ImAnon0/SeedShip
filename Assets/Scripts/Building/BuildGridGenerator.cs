using UnityEngine;

public class BuildGridGenerator : MonoBehaviour
{
    [SerializeField] private BuildSocket socketPrefab;

    [SerializeField]
    private Vector3Int gridSize =
        new Vector3Int(2, 1, 2);

    [SerializeField] private float socketSize = 3f;

    private void Awake()
    {
        GenerateSockets();
    }

    private void GenerateSockets()
    {
        if (socketPrefab == null)
        {
            Debug.LogError(
                "BuildGridGenerator has no socket prefab assigned.");

            return;
        }

        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                for (int z = 0; z < gridSize.z; z++)
                {
                    BuildSocket spawnedSocket =
                        Instantiate(
                            socketPrefab,
                            transform);

                    spawnedSocket.name =
                        $"BuildSocket_{x}_{y}_{z}";

                    spawnedSocket.transform.localPosition =
                        new Vector3(
                            (x + 0.5f) * socketSize,
                            (y + 0.5f) * socketSize,
                            (z + 0.5f) * socketSize);

                    spawnedSocket.transform.localRotation =
                        Quaternion.identity;
                }
            }
        }
    }
}