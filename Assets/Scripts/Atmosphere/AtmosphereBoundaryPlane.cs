using UnityEngine;

public class AtmosphereBoundaryPlane : MonoBehaviour
{
    [SerializeField] private AtmosphereGrid atmosphereGrid;
    [SerializeField] private CellDirection direction;
    [SerializeField] private Vector2Int sizeInCells = Vector2Int.one;
    [SerializeField] private bool startsSealed = true;

    private void Start()
    {
        SetPlaneSealed(startsSealed);
    }

    public void SetPlaneSealed(bool isSealed)
    {
        Vector3Int startingCell =
            atmosphereGrid.WorldToCell(transform.position);

        for (int firstAxis = 0; firstAxis < sizeInCells.x; firstAxis++)
        {
            for (int secondAxis = 0; secondAxis < sizeInCells.y; secondAxis++)
            {
                Vector3Int cellOffset = GetCellOffset(
                    firstAxis,
                    secondAxis);

                Vector3Int cellPosition =
                    startingCell + cellOffset;

                atmosphereGrid.SetBoundarySealed(
                    cellPosition,
                    direction,
                    isSealed);
            }
        }
    }

    private Vector3Int GetCellOffset(
        int firstAxis,
        int secondAxis)
    {
        switch (direction)
        {
            case CellDirection.Top:
            case CellDirection.Bottom:
                return new Vector3Int(
                    firstAxis,
                    0,
                    secondAxis);

            case CellDirection.North:
            case CellDirection.South:
                return new Vector3Int(
                    firstAxis,
                    secondAxis,
                    0);

            case CellDirection.East:
            case CellDirection.West:
                return new Vector3Int(
                    0,
                    secondAxis,
                    firstAxis);

            default:
                return Vector3Int.zero;
        }
    }
}