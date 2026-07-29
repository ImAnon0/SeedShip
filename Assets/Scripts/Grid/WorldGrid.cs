using UnityEngine;

public class WorldGrid : MonoBehaviour
{
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private int buildTileSizeInCells = 3;

    public float CellSize => cellSize;

    public int BuildTileSizeInCells =>
        buildTileSizeInCells;

    public float BuildTileWorldSize =>
        cellSize * buildTileSizeInCells;

    public Vector3Int WorldToAtmosphereCell(
        Vector3 worldPosition)
    {
        Vector3 positionRelativeToGrid =
            worldPosition - transform.position;

        int cellX = Mathf.FloorToInt(
            positionRelativeToGrid.x / cellSize);

        int cellY = Mathf.FloorToInt(
            positionRelativeToGrid.y / cellSize);

        int cellZ = Mathf.FloorToInt(
            positionRelativeToGrid.z / cellSize);

        return new Vector3Int(
            cellX,
            cellY,
            cellZ);
    }

    public Vector3 AtmosphereCellToWorldCenter(
        Vector3Int cellPosition)
    {
        Vector3 localCellCenter = new Vector3(
            (cellPosition.x + 0.5f) * cellSize,
            (cellPosition.y + 0.5f) * cellSize,
            (cellPosition.z + 0.5f) * cellSize);

        return transform.position + localCellCenter;
    }

    public Vector3Int WorldToBuildTile(
        Vector3 worldPosition)
    {
        Vector3 positionRelativeToGrid =
            worldPosition - transform.position;

        float tileWorldSize =
            BuildTileWorldSize;

        int tileX = Mathf.FloorToInt(
            positionRelativeToGrid.x / tileWorldSize);

        int tileY = Mathf.FloorToInt(
            positionRelativeToGrid.y / tileWorldSize);

        int tileZ = Mathf.FloorToInt(
            positionRelativeToGrid.z / tileWorldSize);

        return new Vector3Int(
            tileX,
            tileY,
            tileZ);
    }

    public Vector3 BuildTileToWorldCenter(
        Vector3Int tilePosition)
    {
        float tileWorldSize =
            BuildTileWorldSize;

        Vector3 localTileCenter = new Vector3(
            (tilePosition.x + 0.5f) * tileWorldSize,
            (tilePosition.y + 0.5f) * tileWorldSize,
            (tilePosition.z + 0.5f) * tileWorldSize);

        return transform.position + localTileCenter;
    }

    public Vector3Int GetNeighbourPosition(
        Vector3Int currentPosition,
        CellDirection direction)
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

    public Vector3 GetDirectionVector(
        CellDirection direction)
    {
        switch (direction)
        {
            case CellDirection.Top:
                return Vector3.up;

            case CellDirection.Bottom:
                return Vector3.down;

            case CellDirection.North:
                return Vector3.forward;

            case CellDirection.South:
                return Vector3.back;

            case CellDirection.East:
                return Vector3.right;

            case CellDirection.West:
                return Vector3.left;

            default:
                return Vector3.zero;
        }
    }

    public Vector3 GetBuildFaceCentre(
    Vector3Int tilePosition,
    CellDirection direction)
    {
        Vector3 tileCentre =
            BuildTileToWorldCenter(tilePosition);

        Vector3 directionVector =
            GetDirectionVector(direction);

        return tileCentre +
               directionVector *
               (BuildTileWorldSize * 0.5f);
    }

    public Quaternion GetBuildPieceRotation(
        CellDirection direction)
    {
        switch (direction)
        {
            case CellDirection.North:
                return Quaternion.Euler(
                    0f, 0f, 0f);

            case CellDirection.East:
                return Quaternion.Euler(
                    0f, 90f, 0f);

            case CellDirection.South:
                return Quaternion.Euler(
                    0f, 180f, 0f);

            case CellDirection.West:
                return Quaternion.Euler(
                    0f, 270f, 0f);

            default:
                return Quaternion.identity;
        }
    }

    public Vector3Int BuildTileToMinimumAtmosphereCell(
        Vector3Int tilePosition)
    {
        return new Vector3Int(
            tilePosition.x * buildTileSizeInCells,
            tilePosition.y * buildTileSizeInCells,
            tilePosition.z * buildTileSizeInCells);
    }
}