using UnityEngine;

public abstract class BuildPiece : MonoBehaviour
{
    protected AtmosphereGrid atmosphereGrid;
    protected Vector3Int buildTilePosition;
    protected CellDirection placedDirection;

    public virtual void Initialize(
        AtmosphereGrid incomingAtmosphereGrid,
        Vector3Int incomingBuildTilePosition,
        CellDirection incomingDirection)
    {
        atmosphereGrid =
            incomingAtmosphereGrid;

        buildTilePosition =
            incomingBuildTilePosition;

        placedDirection =
            incomingDirection;

        atmosphereGrid.EnsureBuildTileCells(
            buildTilePosition);
    }

    protected void SetBoundarySealed(bool isSealed)
    {
        atmosphereGrid.SetBuildTileFaceSealed(
            buildTilePosition,
            placedDirection,
            isSealed);
    }

    protected void RescanAtmosphere()
    {
        Vector3Int startingCell =
            atmosphereGrid.GetBuildTileCentreCell(
                buildTilePosition);

        RoomScanResult result =
            atmosphereGrid.ScanRoom(startingCell);

        Debug.Log(
            $"Room sealed: {result.isSealed}, " +
            $"Cells: {result.cellCount}, " +
            $"Volume: {result.volume}");
    }
}