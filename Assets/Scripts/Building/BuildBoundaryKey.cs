using System;
using UnityEngine;

public readonly struct BuildBoundaryKey :
    IEquatable<BuildBoundaryKey>
{
    public Vector3Int TilePosition { get; }
    public CellDirection Direction { get; }

    public BuildBoundaryKey(
        Vector3Int tilePosition,
        CellDirection direction)
    {
        // Store every shared boundary from one consistent side.
        // Tile A East and Tile B West therefore become the same key.
        switch (direction)
        {
            case CellDirection.West:
                TilePosition =
                    tilePosition + Vector3Int.left;
                Direction = CellDirection.East;
                break;

            case CellDirection.South:
                TilePosition =
                    tilePosition + Vector3Int.back;
                Direction = CellDirection.North;
                break;

            case CellDirection.Bottom:
                TilePosition =
                    tilePosition + Vector3Int.down;
                Direction = CellDirection.Top;
                break;

            default:
                TilePosition = tilePosition;
                Direction = direction;
                break;
        }
    }

    public bool Equals(BuildBoundaryKey other)
    {
        return TilePosition == other.TilePosition &&
               Direction == other.Direction;
    }

    public override bool Equals(object obj)
    {
        return obj is BuildBoundaryKey other &&
               Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            return
                (TilePosition.GetHashCode() * 397) ^
                (int)Direction;
        }
    }
}