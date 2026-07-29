using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(WorldGrid))]
public class AtmosphereGrid : MonoBehaviour
{
    [SerializeField] private Transform trackedTransform;
    [SerializeField] private Transform debugCellMarker;

    [Header("Temporary Atmosphere Testing")]
    [SerializeField]
    private float debugFillPressureKPa = 100f;

    [SerializeField]
    [Range(0f, 1f)]
    private float debugFillOxygenFraction = 0.21f;

    [Header("Exterior Atmosphere")]
    [SerializeField]
    private float ambientPressureKPa = 60f;

    [SerializeField]
    [Range(0f, 1f)]
    private float ambientOxygenFraction = 0f;

    private WorldGrid worldGrid;
    private Dictionary<Vector3Int, AtmosphereCell> cells;
    private GameObject activeLeakMarker;
    private Dictionary<Vector3Int, AtmosphereRegion>
    regionByCell;

    private ExteriorAtmosphereRegion exteriorRegion;

    public ExteriorAtmosphereRegion ExteriorRegion =>
        exteriorRegion;

    private int nextRegionId = 1;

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

        regionByCell =
            new Dictionary<Vector3Int, AtmosphereRegion>();

        exteriorRegion =
            new ExteriorAtmosphereRegion(
                ambientPressureKPa,
                ambientOxygenFraction);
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

    public bool TryGetRegionAtCell(
    Vector3Int cellPosition,
    out AtmosphereRegion region)
    {
        return regionByCell.TryGetValue(
            cellPosition,
            out region);
    }

    public bool TryGetRegionAtWorldPosition(
        Vector3 worldPosition,
        out AtmosphereRegion region)
    {
        Vector3Int cellPosition =
            WorldToCell(worldPosition);

        return TryGetRegionAtCell(
            cellPosition,
            out region);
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

    private List<Vector3Int> GetBuildTileFaceCells(
    Vector3Int tilePosition,
    CellDirection direction)
    {
        int tileSize =
            worldGrid.BuildTileSizeInCells;

        Vector3Int minimumCell =
            worldGrid.BuildTileToMinimumAtmosphereCell(
                tilePosition);

        List<Vector3Int> faceCells =
            new List<Vector3Int>(
                tileSize * tileSize);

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

                faceCells.Add(cellPosition);
            }
        }

        return faceCells;
    }

    public void ScanBoundaryRegions(
    Vector3Int tilePosition,
    CellDirection direction)
    {
        if (activeLeakMarker != null)
        {
            activeLeakMarker.SetActive(false);
        }

        List<Vector3Int> firstSideCells =
            GetBuildTileFaceCells(
                tilePosition,
                direction);

        List<Vector3Int> scanSeeds =
            new List<Vector3Int>(
                firstSideCells.Count * 2);

        foreach (Vector3Int firstSideCell
                 in firstSideCells)
        {
            scanSeeds.Add(firstSideCell);

            Vector3Int secondSideCell =
                GetNeighbourPosition(
                    firstSideCell,
                    direction);

            scanSeeds.Add(secondSideCell);
        }

        List<RoomScanResult> scanResults =
            new List<RoomScanResult>();

        List<Vector3Int> startingCells =
            new List<Vector3Int>();

        HashSet<Vector3Int> alreadyScannedCells =
            new HashSet<Vector3Int>();

        foreach (Vector3Int scanSeed
                 in scanSeeds)
        {
            if (alreadyScannedCells.Contains(scanSeed))
            {
                continue;
            }

            if (!TryGetCell(
                    scanSeed,
                    out AtmosphereCell existingCell))
            {
                continue;
            }

            RoomScanResult scanResult =
                ScanRoom(
                    scanSeed,
                    false);

            if (scanResult.visitedCells.Count == 0)
            {
                continue;
            }

            scanResults.Add(scanResult);
            startingCells.Add(scanSeed);

            alreadyScannedCells.UnionWith(
                scanResult.visitedCells);
        }

        if (scanResults.Count == 0)
        {
            Debug.LogWarning(
                $"Boundary scan at tile {tilePosition} " +
                $"found no atmosphere regions.");

            return;
        }

        HashSet<AtmosphereRegion> oldRegions =
            CollectOverlappingRegions(
                scanResults);

        HashSet<Vector3Int> cellsExpectedToBeRemapped =
            CollectCellsFromRegions(
                oldRegions);

        RemoveRegionMappings(oldRegions);

        for (int index = 0;
             index < scanResults.Count;
             index++)
        {
            RoomScanResult scanResult =
                scanResults[index];

            AtmosphereRegion newRegion =
                CreateRegionFromScan(
                    scanResult,
                    oldRegions);

            RegisterRegion(newRegion);

            LogRegionResult(
                $"Affected region " +
                $"{index + 1}/{scanResults.Count}",
                startingCells[index],
                newRegion);
        }

        ValidateRegionMappings(
            cellsExpectedToBeRemapped);

        foreach (RoomScanResult scanResult
                 in scanResults)
        {
            if (!scanResult.isSealed)
            {
                ShowLeakFromResult(scanResult);
                break;
            }
        }
    }

    private void RegisterRegion(
    AtmosphereRegion region)
    {
        foreach (Vector3Int cellPosition
                 in region.Cells)
        {
            regionByCell[cellPosition] =
                region;
        }
    }

    private AtmosphereRegion CreateRegionFromScan(
    RoomScanResult scanResult,
    HashSet<AtmosphereRegion> oldRegions)
    {
        float transferredGasUnits = 0f;
        float transferredOxygenUnits = 0f;

        foreach (AtmosphereRegion oldRegion
                 in oldRegions)
        {
            int overlappingCellCount = 0;

            foreach (Vector3Int cellPosition
                     in scanResult.visitedCells)
            {
                if (oldRegion.Cells.Contains(
                        cellPosition))
                {
                    overlappingCellCount++;
                }
            }

            if (overlappingCellCount == 0 ||
                oldRegion.Cells.Count == 0)
            {
                continue;
            }

            float overlapFraction =
                overlappingCellCount /
                (float)oldRegion.Cells.Count;

            transferredGasUnits +=
                oldRegion.GasUnits *
                overlapFraction;

            transferredOxygenUnits +=
                oldRegion.OxygenUnits *
                overlapFraction;
        }

        float newPressure;
        float newOxygenFraction;

        if (!scanResult.isSealed)
        {
            // Exposed regions equalise with
            // the planet's exterior atmosphere.
            newPressure =
                exteriorRegion.PressureKPa;

            newOxygenFraction =
                exteriorRegion.OxygenFraction;
        }
        else if (scanResult.volume > 0f &&
                 transferredGasUnits > 0f)
        {
            // Existing sealed atmosphere is
            // transferred during splits and merges.
            newPressure =
                transferredGasUnits /
                scanResult.volume;

            newOxygenFraction =
                transferredOxygenUnits /
                transferredGasUnits;
        }
        else
        {
            // A newly sealed room traps the
            // surrounding planetary atmosphere.
            newPressure =
                exteriorRegion.PressureKPa;

            newOxygenFraction =
                exteriorRegion.OxygenFraction;
        }

        AtmosphereRegion newRegion =
            new AtmosphereRegion(
                nextRegionId,
                scanResult.visitedCells,
                scanResult.isSealed,
                scanResult.volume,
                newPressure,
                newOxygenFraction);

        nextRegionId++;

        return newRegion;
    }

    private HashSet<AtmosphereRegion>
    CollectOverlappingRegions(
        List<RoomScanResult> scanResults)
    {
        HashSet<AtmosphereRegion> overlappingRegions =
            new HashSet<AtmosphereRegion>();

        foreach (RoomScanResult scanResult
                 in scanResults)
        {
            foreach (Vector3Int cellPosition
                     in scanResult.visitedCells)
            {
                bool foundRegion =
                    regionByCell.TryGetValue(
                        cellPosition,
                        out AtmosphereRegion existingRegion);

                if (foundRegion)
                {
                    overlappingRegions.Add(
                        existingRegion);
                }
            }
        }

        return overlappingRegions;
    }

    private HashSet<Vector3Int> CollectCellsFromRegions(
    HashSet<AtmosphereRegion> regions)
    {
        HashSet<Vector3Int> collectedCells =
            new HashSet<Vector3Int>();

        foreach (AtmosphereRegion region
                 in regions)
        {
            collectedCells.UnionWith(
                region.Cells);
        }

        return collectedCells;
    }

    private void ValidateRegionMappings(
    HashSet<Vector3Int> cellsExpectedToBeRemapped)
    {
        int missingCellCount = 0;
        Vector3Int firstMissingCell = default;

        foreach (Vector3Int cellPosition
                 in cellsExpectedToBeRemapped)
        {
            if (regionByCell.ContainsKey(cellPosition))
            {
                continue;
            }

            if (missingCellCount == 0)
            {
                firstMissingCell =
                    cellPosition;
            }

            missingCellCount++;
        }

        if (missingCellCount > 0)
        {
            Debug.LogError(
                $"Atmosphere region rebuild left " +
                $"{missingCellCount} cells unmapped. " +
                $"First missing cell: {firstMissingCell}");
        }
    }

    private void LogRegionResult(string regionName, Vector3Int startingCell, AtmosphereRegion region)
    {
        Debug.Log(
            $"{regionName} | " +
            $"Region ID: {region.DebugId} | " +
            $"Start: {startingCell} | " +
            $"Sealed: {region.IsSealed} | " +
            $"Cells: {region.Cells.Count} | " +
            $"Volume: {region.Volume:0.0} m3 | " +
            $"Pressure: {region.PressureKPa:0.0} kPa | " +
            $"Oxygen: {region.OxygenFraction * 100f:0.0}%");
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

    [ContextMenu("Debug Fill Tracked Region")]
    private void DebugFillTrackedRegion()
    {
        if (trackedTransform == null)
        {
            Debug.LogWarning(
                "AtmosphereGrid has no tracked transform.");

            return;
        }

        Vector3Int trackedCell =
            WorldToCell(
                trackedTransform.position);

        bool foundRegion =
            regionByCell.TryGetValue(
                trackedCell,
                out AtmosphereRegion region);

        if (!foundRegion)
        {
            Debug.LogWarning(
                $"No atmosphere region exists at " +
                $"{trackedCell}.");

            return;
        }

        if (!region.IsSealed)
        {
            Debug.LogWarning(
                $"Region {region.DebugId} is exposed and " +
                $"cannot retain pressure.");

            return;
        }

        region.SetAtmosphere(
            debugFillPressureKPa,
            debugFillOxygenFraction);

        Debug.Log(
            $"Filled region {region.DebugId}: " +
            $"{region.PressureKPa:0.0} kPa, " +
            $"{region.OxygenFraction * 100f:0.0}% oxygen.");
    }

    private void RemoveRegionMappings(
    HashSet<AtmosphereRegion> oldRegions)
    {
        foreach (AtmosphereRegion oldRegion
                 in oldRegions)
        {
            foreach (Vector3Int cellPosition
                     in oldRegion.Cells)
            {
                bool isMappedToThisOldRegion =
                    regionByCell.TryGetValue(
                        cellPosition,
                        out AtmosphereRegion mappedRegion) &&
                    ReferenceEquals(
                        mappedRegion,
                        oldRegion);

                if (isMappedToThisOldRegion)
                {
                    regionByCell.Remove(cellPosition);
                }
            }
        }
    }
}