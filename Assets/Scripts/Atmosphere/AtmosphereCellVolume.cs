using UnityEngine;
using System.Collections;

public class AtmosphereCellVolume : MonoBehaviour
{
    [SerializeField] private AtmosphereGrid atmosphereGrid;

    [SerializeField]
    private Vector3Int sizeInCells =
        new Vector3Int(6, 3, 6);


    private IEnumerator Start()
    {
        RegisterCells();

        // Wait one frame so every wall, floor and ceiling
        // has registered its sealed faces first.
        yield return null;

        Vector3Int startingCell =
            atmosphereGrid.WorldToCell(transform.position);

        RoomScanResult result =
            atmosphereGrid.ScanRoom(startingCell);

        Debug.Log(
            $"Room sealed: {result.isSealed}, " +
            $"Cells: {result.cellCount}, " +
            $"Volume: {result.volume}");
    }

    private void RegisterCells()
    {
        Vector3Int startingCell =
            atmosphereGrid.WorldToCell(transform.position);

        for (int x = 0; x < sizeInCells.x; x++)
        {
            for (int y = 0; y < sizeInCells.y; y++)
            {
                for (int z = 0; z < sizeInCells.z; z++)
                {
                    Vector3Int cellPosition =
                        startingCell + new Vector3Int(x, y, z);

                    atmosphereGrid.GetOrCreateCell(cellPosition);
                }
            }
        }

        Debug.Log(
            $"Registered atmosphere volume: " +
            $"{sizeInCells.x * sizeInCells.y * sizeInCells.z} cells");
    }
}