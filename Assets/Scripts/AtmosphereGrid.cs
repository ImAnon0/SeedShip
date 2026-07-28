using UnityEngine;

public class AtmosphereGrid : MonoBehaviour
{
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private Transform trackedTransform;
    [SerializeField] private Transform debugCellMarker;



    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        int cellX = Mathf.FloorToInt(worldPosition.x / cellSize);
        int cellY = Mathf.FloorToInt(worldPosition.y / cellSize);
        int cellZ = Mathf.FloorToInt(worldPosition.z / cellSize);

        return new Vector3Int(cellX, cellY, cellZ);
    }

    public Vector3 CellToWorldCenter(Vector3 cellPosition)
    {
        float worldX = (cellPosition.x + 0.5f) * cellSize;
        float worldY = (cellPosition.y + 0.5f) * cellSize;
        float worldZ = (cellPosition.z + 0.5f) * cellSize;

        return new Vector3(worldX, worldY, worldZ);
    }

    private void Awake()
    {
        
    }

    private void Update()
    {
        Vector3Int currentCell =
            WorldToCell(trackedTransform.position);

        Vector3 currentCellCenter =
            CellToWorldCenter(currentCell);

        debugCellMarker.position = currentCellCenter;
    }
}