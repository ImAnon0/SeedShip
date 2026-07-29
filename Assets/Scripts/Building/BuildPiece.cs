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
        atmosphereGrid.ScanBoundaryRegions(
            buildTilePosition,
            placedDirection);
    }
}