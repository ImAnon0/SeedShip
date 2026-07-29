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

    [Header("Targeting")]
    [SerializeField] private float buildRange = 8f;
    [SerializeField] private LayerMask buildSocketLayer;

    [SerializeField] private AtmosphereGrid atmosphereGrid;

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
            targetedSocket = null;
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

        BuildSocket socket =
            GetSocketContainingCamera();

        if (socket == null)
        {
            ClearTarget();
            return;
        }

        CellDirection direction =
            GetHorizontalLookDirection();

        targetedSocket = socket;
        targetedDirection = direction;

        Vector3 ghostPosition =
            socket.GetFaceCentre(direction);

        Quaternion ghostRotation =
            socket.GetWallRotation(direction);

        ghostInstance.transform.SetPositionAndRotation(
            ghostPosition,
            ghostRotation);

        ghostInstance.SetActive(true);

        currentPlacementValid =
            !socket.IsFaceOccupied(direction);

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

    private void ClearTarget()
    {
        targetedSocket = null;
        currentPlacementValid = false;
        ghostInstance.SetActive(false);
    }

    private void TryPlacePiece()
    {
        if (targetedSocket == null ||
            !currentPlacementValid)
        {
            return;
        }

        bool successfullyOccupied =
            targetedSocket.TryOccupyFace(
                targetedDirection);

        if (!successfullyOccupied)
        {
            return;
        }

        GameObject selectedPrefab =
            buildPrefabs[selectedPrefabIndex];

        Instantiate(
            selectedPrefab,
            targetedSocket.GetFaceCentre(
                targetedDirection),
            targetedSocket.GetWallRotation(
                targetedDirection));

        targetedSocket.SetAtmosphereFaceSealed(atmosphereGrid, targetedDirection, true);

        RescanAtmosphereFromCamera();

        currentPlacementValid = false;
        SetGhostMaterial(false);
    }

    private BuildSocket GetSocketContainingCamera()
    {
        Collider[] overlappingColliders =
            Physics.OverlapSphere(
                playerCamera.transform.position,
                0.05f,
                buildSocketLayer,
                QueryTriggerInteraction.Collide);

        BuildSocket closestSocket = null;
        float closestDistanceSquared = float.MaxValue;

        foreach (Collider overlappingCollider
                 in overlappingColliders)
        {
            BuildSocket socket =
                overlappingCollider
                    .GetComponentInParent<BuildSocket>();

            if (socket == null)
            {
                continue;
            }

            float distanceSquared =
                (socket.transform.position -
                 playerCamera.transform.position)
                .sqrMagnitude;

            if (distanceSquared <
                closestDistanceSquared)
            {
                closestDistanceSquared =
                    distanceSquared;

                closestSocket = socket;
            }
        }

        return closestSocket;
    }

    private void RescanAtmosphereFromCamera()
    {
        if (atmosphereGrid == null)
        {
            Debug.LogWarning(
                "BuildController has no AtmosphereGrid assigned.");

            return;
        }

        Vector3Int startingCell =
            atmosphereGrid.WorldToCell(
                playerCamera.transform.position);

        RoomScanResult result =
            atmosphereGrid.ScanRoom(startingCell);

        Debug.Log(
            $"Room sealed: {result.isSealed}, " +
            $"Cells: {result.cellCount}, " +
            $"Volume: {result.volume}");
    }
}