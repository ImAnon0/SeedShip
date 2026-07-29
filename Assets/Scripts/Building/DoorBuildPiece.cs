using UnityEngine;

public class DoorBuildPiece : BuildPiece
{
    [SerializeField]
    private GameObject doorPanel;

    private bool isOpen;

    public override void Initialize(
        AtmosphereGrid incomingAtmosphereGrid,
        Vector3Int incomingBuildTilePosition,
        CellDirection incomingDirection)
    {
        base.Initialize(
            incomingAtmosphereGrid,
            incomingBuildTilePosition,
            incomingDirection);

        isOpen = false;

        ApplyDoorState();
        RescanAtmosphere();
    }

    public void ToggleDoor()
    {
        isOpen = !isOpen;

        ApplyDoorState();
        RescanAtmosphere();
    }

    private void ApplyDoorState()
    {
        if (doorPanel != null)
        {
            doorPanel.SetActive(!isOpen);
        }

        SetBoundarySealed(!isOpen);
    }
}