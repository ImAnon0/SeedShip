using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(WorldGrid))]
public class BuildGrid : MonoBehaviour
{
    private HashSet<BuildBoundaryKey>
        occupiedBoundaries;

    private void Awake()
    {
        occupiedBoundaries =
            new HashSet<BuildBoundaryKey>();
    }

    public bool IsFaceOccupied(
        Vector3Int tilePosition,
        CellDirection direction)
    {
        BuildBoundaryKey boundaryKey =
            new BuildBoundaryKey(
                tilePosition,
                direction);

        return occupiedBoundaries.Contains(
            boundaryKey);
    }

    public bool TryOccupyFace(
        Vector3Int tilePosition,
        CellDirection direction)
    {
        BuildBoundaryKey boundaryKey =
            new BuildBoundaryKey(
                tilePosition,
                direction);

        return occupiedBoundaries.Add(
            boundaryKey);
    }

    public bool ReleaseFace(
        Vector3Int tilePosition,
        CellDirection direction)
    {
        BuildBoundaryKey boundaryKey =
            new BuildBoundaryKey(
                tilePosition,
                direction);

        return occupiedBoundaries.Remove(
            boundaryKey);
    }
}