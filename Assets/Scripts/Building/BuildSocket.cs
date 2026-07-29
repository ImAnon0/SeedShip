using UnityEngine;
using System.Collections.Generic;

public class BuildSocket : MonoBehaviour
{
    [SerializeField] private float socketSize = 3f;

    private HashSet<CellDirection> occupiedFaces =
    new HashSet<CellDirection>();

    public Vector3 GetFaceCentre(CellDirection direction)
    {
        Vector3 directionVector = GetDirectionVector(direction);

        return transform.position +
               directionVector * (socketSize * 0.5f);
    }

    public Quaternion GetWallRotation(CellDirection direction)
    {
        switch (direction)
        {
            case CellDirection.North:
                return Quaternion.Euler(0f, 0f, 0f);

            case CellDirection.East:
                return Quaternion.Euler(0f, 90f, 0f);

            case CellDirection.South:
                return Quaternion.Euler(0f, 180f, 0f);

            case CellDirection.West:
                return Quaternion.Euler(0f, 270f, 0f);

            default:
                return Quaternion.identity;
        }
    }

    private Vector3 GetDirectionVector(CellDirection direction)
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

    public bool IsFaceOccupied(CellDirection direction)
    {
        return occupiedFaces.Contains(direction);
    }

    public bool TryOccupyFace(CellDirection direction)
    {
        return occupiedFaces.Add(direction);
    }

    public void SetAtmosphereFaceSealed(AtmosphereGrid atmosphereGrid, CellDirection direction, bool isSealed)
    {
        int cellsPerAxis =
            Mathf.RoundToInt(socketSize / atmosphereGrid.CellSize);

        Vector3 socketMinimum =
            transform.position -
            Vector3.one * (socketSize * 0.5f);

        Vector3Int minimumCell =
            atmosphereGrid.WorldToCell(
                socketMinimum + Vector3.one * 0.01f);

        for (int firstAxis = 0; firstAxis < cellsPerAxis; firstAxis++)
        {
            for (int secondAxis = 0; secondAxis < cellsPerAxis; secondAxis++)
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
                                cellsPerAxis - 1);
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
                                cellsPerAxis - 1,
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
                                cellsPerAxis - 1,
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

                atmosphereGrid.SetBoundarySealed(
                    cellPosition,
                    direction,
                    isSealed);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(
            transform.position,
            Vector3.one * socketSize);
    }


}