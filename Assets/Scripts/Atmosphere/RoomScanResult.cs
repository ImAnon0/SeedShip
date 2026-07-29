using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RoomScanResult
{
    public bool isSealed;
    public int cellCount;
    public float volume;

    public HashSet<Vector3Int> visitedCells =
        new HashSet<Vector3Int>();

    public bool hasLeak;
    public Vector3Int leakingCellPosition;
    public Vector3Int missingNeighbourPosition;
}