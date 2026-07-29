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

    public RoomScanResult ScanRoom(
    Vector3Int startingPosition,
    bool showLeakMarker = true)
    {
        if (showLeakMarker &&
            activeLeakMarker != null)
        {
            activeLeakMarker.SetActive(false);
        }

        RoomScanResult result =
            new RoomScanResult();

        if (!TryGetCell(
                startingPosition,
                out AtmosphereCell startingCell))
        {
            result.isSealed = false;
            return result;
        }

        Queue<Vector3Int> cellsToCheck =
            new Queue<Vector3Int>();

        cellsToCheck.Enqueue(startingPosition);
        result.visitedCells.Add(startingPosition);

        bool foundLeak = false;

        while (cellsToCheck.Count > 0)
        {
            Vector3Int currentPosition =
                cellsToCheck.Dequeue();

            AtmosphereCell currentCell =
                cells[currentPosition];

            foreach (CellDirection direction
                     in allDirections)
            {
                if (currentCell.IsFaceSealed(direction))
                {
                    continue;
                }

                Vector3Int neighbourPosition =
                    GetNeighbourPosition(
                        currentPosition,
                        direction);

                if (!TryGetCell(
                        neighbourPosition,
                        out AtmosphereCell neighbourCell))
                {
                    if (!foundLeak)
                    {
                        foundLeak = true;

                        result.hasLeak = true;
                        result.leakingCellPosition =
                            currentPosition;

                        result.missingNeighbourPosition =
                            neighbourPosition;

                        if (showLeakMarker)
                        {
                            ShowLeakMarker(
                                currentPosition,
                                neighbourPosition);

                            Debug.Log(
                                $"Atmosphere leak: cell " +
                                $"{currentPosition} is open " +
                                $"toward {direction}. " +
                                $"Missing neighbour: " +
                                $"{neighbourPosition}");
                        }
                    }

                    continue;
                }

                bool newlyDiscovered =
                    result.visitedCells.Add(
                        neighbourPosition);

                if (newlyDiscovered)
                {
                    cellsToCheck.Enqueue(
                        neighbourPosition);
                }
            }
        }

        result.isSealed = !foundLeak;
        result.cellCount =
            result.visitedCells.Count;

        result.volume =
            result.cellCount *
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

    public Vector3Int GetBuildTileFaceCentreCell(
    Vector3Int tilePosition,
    CellDirection direction)
    {
        int tileSize =
            worldGrid.BuildTileSizeInCells;

        int centreOffset =
            tileSize / 2;

        Vector3Int minimumCell =
            worldGrid.BuildTileToMinimumAtmosphereCell(
                tilePosition);

        switch (direction)
        {
            case CellDirection.North:
                return minimumCell +
                       new Vector3Int(
                           centreOffset,
                           centreOffset,
                           tileSize - 1);

            case CellDirection.South:
                return minimumCell +
                       new Vector3Int(
                           centreOffset,
                           centreOffset,
                           0);

            case CellDirection.East:
                return minimumCell +
                       new Vector3Int(
                           tileSize - 1,
                           centreOffset,
                           centreOffset);

            case CellDirection.West:
                return minimumCell +
                       new Vector3Int(
                           0,
                           centreOffset,
                           centreOffset);

            case CellDirection.Top:
                return minimumCell +
                       new Vector3Int(
                           centreOffset,
                           tileSize - 1,
                           centreOffset);

            case CellDirection.Bottom:
                return minimumCell +
                       new Vector3Int(
                           centreOffset,
                           0,
                           centreOffset);

            default:
                return minimumCell;
        }
    }

    public void ScanBoundaryRegions(
    Vector3Int tilePosition,
    CellDirection direction)
    {
        if (activeLeakMarker != null)
        {
            activeLeakMarker.SetActive(false);
        }

        Vector3Int firstSideCell =
            GetBuildTileFaceCentreCell(
                tilePosition,
                direction);

        Vector3Int secondSideCell =
            GetNeighbourPosition(
                firstSideCell,
                direction);

        RoomScanResult firstResult =
            ScanRoom(
                firstSideCell,
                false);

        bool bothSidesConnected =
            firstResult.visitedCells.Contains(
                secondSideCell);

        if (bothSidesConnected)
        {
            LogRegionResult(
                "Both door sides share one region",
                firstSideCell,
                firstResult);

            ShowLeakFromResult(firstResult);
            return;
        }

        RoomScanResult secondResult =
            ScanRoom(
                secondSideCell,
                false);

        LogRegionResult(
            "Door side A",
            firstSideCell,
            firstResult);

        LogRegionResult(
            "Door side B",
            secondSideCell,
            secondResult);

        if (!firstResult.isSealed)
        {
            ShowLeakFromResult(firstResult);
        }
        else if (!secondResult.isSealed)
        {
            ShowLeakFromResult(secondResult);
        }
    }

    private void LogRegionResult(
    string regionName,
    Vector3Int startingCell,
    RoomScanResult result)
    {
        Debug.Log(
            $"{regionName} | " +
            $"Start: {startingCell} | " +
            $"Sealed: {result.isSealed} | " +
            $"Cells: {result.cellCount} | " +
            $"Volume: {result.volume}");
    }

    private void ShowLeakFromResult(
        RoomScanResult result)
    {
        if (!result.hasLeak)
        {
            return;
        }

        ShowLeakMarker(
            result.leakingCellPosition,
            result.missingNeighbourPosition);
    }
}