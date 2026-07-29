using UnityEngine;
using System.Collections.Generic;

public class AtmosphereGrid : MonoBehaviour
{
    public float CellSize => cellSize;

    [SerializeField] private float cellSize = 1f;
    [SerializeField] private Transform trackedTransform;

    private Dictionary<Vector3Int, AtmosphereCell> cells;

    private static readonly CellDirection[] allDirections =
    {
        CellDirection.Top,
        CellDirection.Bottom,
        CellDirection.North,
        CellDirection.South,
        CellDirection.East,
        CellDirection.West
    };

    private GameObject activeLeakMarker;

    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        int cellX = Mathf.FloorToInt(worldPosition.x / cellSize);
        int cellY = Mathf.FloorToInt(worldPosition.y / cellSize);
        int cellZ = Mathf.FloorToInt(worldPosition.z / cellSize);

        return new Vector3Int(cellX, cellY, cellZ);
    }

    public Vector3 CellToWorldCenter(Vector3Int cellPosition)
    {
        float worldX = (cellPosition.x + 0.5f) * cellSize;
        float worldY = (cellPosition.y + 0.5f) * cellSize;
        float worldZ = (cellPosition.z + 0.5f) * cellSize;

        return new Vector3(worldX, worldY, worldZ);
    }

    private void Awake()
    {
        cells = new Dictionary<Vector3Int, AtmosphereCell>();
    }

    private void Update()
    {
        Vector3Int currentCell =
            WorldToCell(trackedTransform.position);

        Vector3 currentCellCenter =
            CellToWorldCenter(currentCell);
    }

    public AtmosphereCell GetOrCreateCell(Vector3Int cellPosition)
    {
        if (!cells.TryGetValue(cellPosition, out AtmosphereCell existingCell))
        {
            existingCell = new AtmosphereCell();
            cells.Add(cellPosition, existingCell);
        }

        return existingCell;
    }

    public Vector3Int GetNeighbourPosition(Vector3Int currentPosition, CellDirection direction)
    {
        switch (direction)
        {
            case CellDirection.Top:
                return currentPosition + Vector3Int.up;

            case CellDirection.Bottom:
                return currentPosition + Vector3Int.down;

            case CellDirection.North:
                return currentPosition + Vector3Int.forward;

            case CellDirection.South:
                return currentPosition + Vector3Int.back;

            case CellDirection.East:
                return currentPosition + Vector3Int.right;

            case CellDirection.West:
                return currentPosition + Vector3Int.left;

            default:
                return currentPosition;
        }
    }

    public CellDirection GetOppositeDirection(CellDirection direction)
    {
        switch (direction)
        {
            case CellDirection.Top:
                return CellDirection.Bottom;

            case CellDirection.Bottom:
                return CellDirection.Top;

            case CellDirection.North:
                return CellDirection.South;

            case CellDirection.South:
                return CellDirection.North;

            case CellDirection.East:
                return CellDirection.West;

            case CellDirection.West:
                return CellDirection.East;

            default:
                return direction;
        }
    }

    public void SetBoundarySealed(Vector3Int cellPosition, CellDirection direction, bool isSealed)
    {
        AtmosphereCell currentCell = GetOrCreateCell(cellPosition);

        Vector3Int neighbourPosition =
            GetNeighbourPosition(cellPosition, direction);

        AtmosphereCell neighbourCell =
            GetOrCreateCell(neighbourPosition);

        currentCell.SetFaceSealed(direction, isSealed);

        CellDirection oppositeDirection =
            GetOppositeDirection(direction);

        neighbourCell.SetFaceSealed(oppositeDirection, isSealed);
    }

    public bool TryGetCell(Vector3Int cellPosition, out AtmosphereCell existingCell)
    {
        return cells.TryGetValue(cellPosition, out existingCell);
    }

    public RoomScanResult ScanRoom(Vector3Int startingPosition)
    {
        if (activeLeakMarker != null)
        {
            activeLeakMarker.SetActive(false);
        }

        RoomScanResult result = new RoomScanResult();

        if (!TryGetCell(startingPosition, out AtmosphereCell startingCell))
        {
            result.isSealed = false;
            return result;
        }

        Queue<Vector3Int> cellsToCheck = new Queue<Vector3Int>();
        HashSet<Vector3Int> visitedCells = new HashSet<Vector3Int>();

        cellsToCheck.Enqueue(startingPosition);
        visitedCells.Add(startingPosition);

        while (cellsToCheck.Count > 0)
        {
            Vector3Int currentPosition = cellsToCheck.Dequeue();

            AtmosphereCell currentCell =
                cells[currentPosition];

            foreach (CellDirection direction in allDirections)
            {
                if (currentCell.IsFaceSealed(direction))
                {
                    continue;
                }

                Vector3Int neighbourPosition =
                    GetNeighbourPosition(currentPosition, direction);

                if (!TryGetCell(
                        neighbourPosition,
                        out AtmosphereCell neighbourCell))
                {
                    ShowLeakMarker(
                        currentPosition,
                        neighbourPosition);

                    Debug.Log(
                        $"Atmosphere leak: cell {currentPosition} " +
                        $"is open toward {direction}. " +
                        $"Missing neighbour: {neighbourPosition}");

                    result.isSealed = false;
                    result.cellCount = visitedCells.Count;
                    result.volume =
                        visitedCells.Count *
                        cellSize *
                        cellSize *
                        cellSize;

                    return result;
                }

                if (visitedCells.Add(neighbourPosition))
                {
                    cellsToCheck.Enqueue(neighbourPosition);
                }
            }
        }

        result.isSealed = true;
        result.cellCount = visitedCells.Count;
        result.volume =
            visitedCells.Count *
            cellSize *
            cellSize *
            cellSize;

        return result;
    }

    private void ShowLeakMarker(Vector3Int leakingCellPosition, Vector3Int missingNeighbourPosition)
    {
        if (activeLeakMarker == null)
        {
            activeLeakMarker =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            activeLeakMarker.name = "Atmosphere Leak Marker";

            activeLeakMarker.transform.localScale =
                Vector3.one * (cellSize * 0.3f);

            Collider markerCollider =
                activeLeakMarker.GetComponent<Collider>();

            Destroy(markerCollider);

            Renderer markerRenderer =
                activeLeakMarker.GetComponent<Renderer>();

            markerRenderer.material.color = Color.red;
        }

        Vector3 leakDirection =
            missingNeighbourPosition - leakingCellPosition;

        activeLeakMarker.transform.position =
            CellToWorldCenter(leakingCellPosition) +
            leakDirection * (cellSize * 0.35f);

        activeLeakMarker.SetActive(true);
    }
}