using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(WorldGrid))]
public class AtmosphereGrid : MonoBehaviour
{
    [SerializeField] private Transform trackedTransform;
    [SerializeField] private Transform debugCellMarker;

    private WorldGrid worldGrid;
    private Dictionary<Vector3Int, AtmosphereCell> cells;
    private GameObject activeLeakMarker;

    public float CellSize => worldGrid.CellSize;

    private static readonly CellDirection[] allDirections =
    {
        CellDirection.Top,
        CellDirection.Bottom,
        CellDirection.North,
        CellDirection.South,
        CellDirection.East,
        CellDirection.West
    };

    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        return worldGrid.WorldToAtmosphereCell(worldPosition);
    }

    public Vector3 CellToWorldCenter(Vector3Int cellPosition)
    {
        return worldGrid.AtmosphereCellToWorldCenter(cellPosition);
    }

    private void Awake()
    {
        worldGrid = GetComponent<WorldGrid>();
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
        return worldGrid.GetNeighbourPosition(currentPosition, direction);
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
                        CellSize *
                        CellSize *
                        CellSize;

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
            CellSize *
            CellSize *
            CellSize;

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
                Vector3.one * (CellSize * 0.3f);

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
            leakDirection * (CellSize * 0.35f);

        activeLeakMarker.SetActive(true);
    }

    public void EnsureBuildTileCells(Vector3Int tilePosition)
    {
        int tileSize =
            worldGrid.BuildTileSizeInCells;

        Vector3Int minimumCell =
            worldGrid.BuildTileToMinimumAtmosphereCell(
                tilePosition);

        for (int x = 0; x < tileSize; x++)
        {
            for (int y = 0; y < tileSize; y++)
            {
                for (int z = 0; z < tileSize; z++)
                {
                    Vector3Int cellPosition =
                        minimumCell +
                        new Vector3Int(x, y, z);

                    GetOrCreateCell(cellPosition);
                }
            }
        }
    }

    public Vector3Int GetBuildTileCentreCell(
        Vector3Int tilePosition)
    {
        int centreOffset =
            worldGrid.BuildTileSizeInCells / 2;

        Vector3Int minimumCell =
            worldGrid.BuildTileToMinimumAtmosphereCell(
                tilePosition);

        return minimumCell +
               new Vector3Int(
                   centreOffset,
                   centreOffset,
                   centreOffset);
    }

    public void SetBuildTileFaceSealed(
        Vector3Int tilePosition,
        CellDirection direction,
        bool isSealed)
    {
        EnsureBuildTileCells(tilePosition);

        int tileSize =
            worldGrid.BuildTileSizeInCells;

        Vector3Int minimumCell =
            worldGrid.BuildTileToMinimumAtmosphereCell(
                tilePosition);

        for (int firstAxis = 0;
             firstAxis < tileSize;
             firstAxis++)
        {
            for (int secondAxis = 0;
                 secondAxis < tileSize;
                 secondAxis++)
            {
                Vector3Int cellPosition;

                switch (direction)
                {
                    case CellDirection.North:
                        cellPosition =
                            minimumCell +
                            new Vector3Int(
                                firstAxis,
                                secondAxis,
                                tileSize - 1);
                        break;

                    case CellDirection.South:
                        cellPosition =
                            minimumCell +
                            new Vector3Int(
                                firstAxis,
                                secondAxis,
                                0);
                        break;

                    case CellDirection.East:
                        cellPosition =
                            minimumCell +
                            new Vector3Int(
                                tileSize - 1,
                                secondAxis,
                                firstAxis);
                        break;

                    case CellDirection.West:
                        cellPosition =
                            minimumCell +
                            new Vector3Int(
                                0,
                                secondAxis,
                                firstAxis);
                        break;

                    case CellDirection.Top:
                        cellPosition =
                            minimumCell +
                            new Vector3Int(
                                firstAxis,
                                tileSize - 1,
                                secondAxis);
                        break;

                    case CellDirection.Bottom:
                        cellPosition =
                            minimumCell +
                            new Vector3Int(
                                firstAxis,
                                0,
                                secondAxis);
                        break;

                    default:
                        continue;
                }

                SetBoundarySealed(
                    cellPosition,
                    direction,
                    isSealed);
            }
        }
    }
}