using UnityEngine;

public class SolidBuildPiece : BuildPiece
{
    public override void Initialize(
        AtmosphereGrid incomingAtmosphereGrid,
        Vector3Int incomingBuildTilePosition,
        CellDirection incomingDirection)
    {
        base.Initialize(
            incomingAtmosphereGrid,
            incomingBuildTilePosition,
            incomingDirection);

        SetBoundarySealed(true);
        RescanAtmosphere();
    }
}