using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Temporary V0 mining tool.
/// Hold the left mouse button while aiming at a VoxelTerrain collider.
/// </summary>
public sealed class VoxelTerrainMiner : MonoBehaviour
{
    [Header("Raycast")]
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.1f)] private float maximumDistance = 8f;
    [SerializeField] private LayerMask mineableLayers = ~0;

    [Header("Mining brush")]
    [SerializeField, Min(0.1f)] private float radius = 1.75f;
    [SerializeField, Min(0.01f)] private float strengthPerPulse = 1.35f;
    [SerializeField, Min(0.02f)] private float secondsBetweenPulses = 0.12f;
    [SerializeField, Range(0f, 1f)] private float pushIntoSurface = 0.35f;

    private float nextMiningTime;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.isPressed || Time.time < nextMiningTime)
        {
            return;
        }

        nextMiningTime = Time.time + secondsBetweenPulses;
        TryMine();
    }

    private void TryMine()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("VoxelTerrainMiner needs a player camera.", this);
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                maximumDistance,
                mineableLayers,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }

        VoxelTerrain terrain = hit.collider.GetComponentInParent<VoxelTerrain>();
        if (terrain == null)
        {
            return;
        }

        // Move the brush centre slightly inside the rock so a click removes volume
        // instead of merely shaving the outermost surface.
        Vector3 miningCentre = hit.point - hit.normal * (radius * pushIntoSurface);
        terrain.MineSphere(miningCentre, radius, strengthPerPulse);
    }
}
