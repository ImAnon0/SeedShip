using UnityEngine;
using UnityEngine.InputSystem;

public class BuildController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject[] buildPrefabs;

    [Header("Ghost Materials")]
    [SerializeField] private Material validGhostMaterial;
    [SerializeField] private Material invalidGhostMaterial;

    [SerializeField] private WorldGrid worldGrid;
    [SerializeField] private BuildGrid buildGrid;
    [SerializeField] private AtmosphereGrid atmosphereGrid;

    private Vector3Int targetedTilePosition;

    private bool buildModeEnabled;
    private int selectedPrefabIndex;

    private GameObject ghostInstance;
    private BuildSocket targetedSocket;
    private CellDirection targetedDirection;
    private bool currentPlacementValid;

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null)
        {
            return;
        }

        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            SetBuildMode(!buildModeEnabled);
        }

        if (!buildModeEnabled)
        {
            return;
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            CyclePrefab(-1);
        }

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            CyclePrefab(1);
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            SetBuildMode(false);
            return;
        }

        UpdateGhostPreview();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryPlacePiece();
        }
    }

    private void SetBuildMode(bool isEnabled)
    {
        buildModeEnabled = isEnabled;

        if (buildModeEnabled)
        {
            CreateGhost();
        }
        else
        {
            DestroyGhost();
        }
    }

    private void CreateGhost()
    {
        DestroyGhost();

        if (buildPrefabs == null || buildPrefabs.Length == 0)
        {
            Debug.LogWarning("BuildController has no build prefabs.");
            return;
        }

        GameObject selectedPrefab =
            buildPrefabs[selectedPrefabIndex];

        ghostInstance = Instantiate(selectedPrefab);
        ghostInstance.name =
            $"{selectedPrefab.name}_Ghost";

        Collider[] ghostColliders =
            ghostInstance.GetComponentsInChildren<Collider>();

        foreach (Collider ghostCollider in ghostColliders)
        {
            ghostCollider.enabled = false;
        }

        MonoBehaviour[] ghostBehaviours =
            ghostInstance.GetComponentsInChildren<MonoBehaviour>();

        foreach (MonoBehaviour ghostBehaviour in ghostBehaviours)
        {
            ghostBehaviour.enabled = false;
        }

        ghostInstance.SetActive(false);
    }

    private void DestroyGhost()
    {
        if (ghostInstance != null)
        {
            Destroy(ghostInstance);
            ghostInstance = null;
        }
    }

    private void CyclePrefab(int direction)
    {
        if (buildPrefabs == null || buildPrefabs.Length == 0)
        {
            return;
        }

        selectedPrefabIndex += direction;

        if (selectedPrefabIndex < 0)
        {
            selectedPrefabIndex =
                buildPrefabs.Length - 1;
        }
        else if (selectedPrefabIndex >= buildPrefabs.Length)
        {
            selectedPrefabIndex = 0;
        }

        CreateGhost();
    }

    private void UpdateGhostPreview()
    {
        if (ghostInstance == null)
        {
            return;
        }

        Vector3Int tilePosition =
            worldGrid.WorldToBuildTile(
                playerCamera.transform.position);

        CellDirection direction =
            GetPlacementDirection();

        targetedTilePosition =
            tilePosition;

        targetedDirection =
            direction;

        Vector3 ghostPosition =
            worldGrid.GetBuildFaceCentre(
                tilePosition,
                direction);

        Quaternion ghostRotation =
            worldGrid.GetBuildPieceRotation(
                direction);

        ghostInstance.transform.SetPositionAndRotation(
            ghostPosition,
            ghostRotation);

        ghostInstance.SetActive(true);

        currentPlacementValid =
            !buildGrid.IsFaceOccupied(
                tilePosition,
                direction);

        SetGhostMaterial(currentPlacementValid);
    }

    private CellDirection GetHorizontalLookDirection()
    {
        Vector3 lookDirection =
            playerCamera.transform.forward;

        lookDirection.y = 0f;
        lookDirection.Normalize();

        if (Mathf.Abs(lookDirection.x) >
            Mathf.Abs(lookDirection.z))
        {
            return lookDirection.x >= 0f
                ? CellDirection.East
                : CellDirection.West;
        }

        return lookDirection.z >= 0f
            ? CellDirection.North
            : CellDirection.South;
    }

    private void SetGhostMaterial(bool isValid)
    {
        Material selectedMaterial = isValid
            ? validGhostMaterial
            : invalidGhostMaterial;

        if (selectedMaterial == null)
        {
            return;
        }

        Renderer[] ghostRenderers =
            ghostInstance.GetComponentsInChildren<Renderer>();

        foreach (Renderer ghostRenderer in ghostRenderers)
        {
            ghostRenderer.sharedMaterial =
                selectedMaterial;
        }
    }

    private void TryPlacePiece()
    {
        if (!currentPlacementValid)
        {
            return;
        }

        bool successfullyOccupied =
            buildGrid.TryOccupyFace(
                targetedTilePosition,
                targetedDirection);

        if (!successfullyOccupied)
        {
            return;
        }

        GameObject selectedPrefab =
            buildPrefabs[selectedPrefabIndex];

        GameObject placedObject = Instantiate(
            selectedPrefab,
            worldGrid.GetBuildFaceCentre(
                targetedTilePosition,
                targetedDirection),
            worldGrid.GetBuildPieceRotation(
                targetedDirection));

        BuildPiece placedPiece =
            placedObject.GetComponent<BuildPiece>();

        if (placedPiece == null)
        {
            Debug.LogWarning(
                $"{placedObject.name} has no BuildPiece component.");

            buildGrid.ReleaseFace(
                targetedTilePosition,
                targetedDirection);

            Destroy(placedObject);
            return;
        }

        placedPiece.Initialize(
            atmosphereGrid,
            targetedTilePosition,
            targetedDirection);

        currentPlacementValid = false;
        SetGhostMaterial(false);
    }
    private CellDirection GetPlacementDirection()
    {
        GameObject selectedPrefab =
            buildPrefabs[selectedPrefabIndex];

        BuildPieceDefinition definition =
            selectedPrefab.GetComponent<BuildPieceDefinition>();

        if (definition == null)
        {
            Debug.LogWarning(
                $"{selectedPrefab.name} has no BuildPieceDefinition.");

            return GetHorizontalLookDirection();
        }

        switch (definition.SurfaceType)
        {
            case BuildSurfaceType.Floor:
                return CellDirection.Bottom;

            case BuildSurfaceType.Ceiling:
                return CellDirection.Top;

            case BuildSurfaceType.Wall:
            default:
                return GetHorizontalLookDirection();
        }
    }
}