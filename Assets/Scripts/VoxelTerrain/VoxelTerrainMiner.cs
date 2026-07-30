using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Temporary voxel and ore mining tool.
///
/// Ore receives mild aiming assistance.
/// Terrain requires a short drill warm-up and is removed in smaller bites.
/// </summary>
public sealed class VoxelTerrainMiner : MonoBehaviour
{
    [Header("Mining reach")]
    [SerializeField] private Camera playerCamera;

    [SerializeField, Min(0.1f)]
    private float miningReach = 4.5f;

    [SerializeField]
    private LayerMask mineableLayers = ~0;

    [Header("Ore targeting")]
    [Tooltip(
        "Radius around the centre ray that can catch a nearby ore rock.")]
    [SerializeField, Min(0f)]
    private float oreAimAssistRadius = 0.3f;

    [Tooltip(
        "Allows a near-surface ore collider to take priority slightly " +
        "behind the exact terrain hit.")]
    [SerializeField, Min(0f)]
    private float oreDepthAllowance = 0.45f;

    [SerializeField, Min(0.02f)]
    private float oreSecondsBetweenPulses = 0.16f;

    [Header("Terrain drilling")]
    [Tooltip(
        "How long the drill must remain on approximately the same point " +
        "before terrain begins breaking.")]
    [SerializeField, Min(0f)]
    private float terrainWarmupSeconds = 0.3f;

    [Tooltip(
        "Delay between terrain bites after the drill has warmed up.")]
    [SerializeField, Min(0.02f)]
    private float terrainSecondsBetweenBites = 0.16f;

    [Tooltip(
        "Radius of each removed terrain bite.")]
    [SerializeField, Min(0.1f)]
    private float terrainBrushRadius = 0.8f;

    [Tooltip(
        "Density removed by each terrain bite.")]
    [SerializeField, Min(0.01f)]
    private float terrainStrengthPerBite = 0.65f;

    [Tooltip(
        "Moves the mining centre slightly underneath the visible surface.")]
    [SerializeField, Range(0f, 1f)]
    private float terrainPushIntoSurface = 0.3f;

    [Tooltip(
        "Moving farther than this starts the drill warm-up again.")]
    [SerializeField, Min(0.05f)]
    private float terrainAimTolerance = 0.55f;

    private float nextOreMiningTime;

    private VoxelTerrain trackedTerrain;
    private Vector3 trackedTerrainPoint;

    private float terrainHoldStartTime;
    private float nextTerrainBiteTime;

    private bool trackingTerrain;
    private bool terrainDrillWarmedUp;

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

        if (mouse == null ||
            !mouse.leftButton.isPressed)
        {
            ResetTerrainDrilling();
            return;
        }

        TryMine();
    }

    private void TryMine()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning(
                "VoxelTerrainMiner needs a player camera.",
                this);

            return;
        }

        Ray miningRay = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward);

        bool hitSomething = Physics.Raycast(
            miningRay,
            out RaycastHit directHit,
            miningReach,
            mineableLayers,
            QueryTriggerInteraction.Ignore);

        float directHitDistance = hitSomething
            ? directHit.distance
            : miningReach;

        OreRock assistedOreRock =
            FindAssistedOreTarget(
                miningRay,
                directHitDistance);

        if (assistedOreRock != null)
        {
            ResetTerrainDrilling();

            if (Time.time >= nextOreMiningTime)
            {
                nextOreMiningTime =
                    Time.time + oreSecondsBetweenPulses;

                assistedOreRock.MinePulse();
            }

            return;
        }

        if (!hitSomething)
        {
            ResetTerrainDrilling();
            return;
        }

        VoxelTerrain terrain =
            directHit.collider.GetComponentInParent<VoxelTerrain>();

        if (terrain == null)
        {
            ResetTerrainDrilling();
            return;
        }

        ProcessTerrainDrilling(
            terrain,
            directHit);
    }

    private OreRock FindAssistedOreTarget(
        Ray miningRay,
        float directHitDistance)
    {
        RaycastHit[] assistedHits =
            Physics.SphereCastAll(
                miningRay,
                oreAimAssistRadius,
                miningReach,
                mineableLayers,
                QueryTriggerInteraction.Ignore);

        OreRock nearestOreRock = null;
        float nearestOreDistance =
            float.PositiveInfinity;

        float maximumAllowedOreDistance =
            directHitDistance + oreDepthAllowance;

        foreach (RaycastHit assistedHit in assistedHits)
        {
            OreRock oreRock =
                assistedHit.collider
                    .GetComponentInParent<OreRock>();

            if (oreRock == null)
            {
                continue;
            }

            if (assistedHit.distance >
                maximumAllowedOreDistance)
            {
                continue;
            }

            if (assistedHit.distance >=
                nearestOreDistance)
            {
                continue;
            }

            nearestOreDistance =
                assistedHit.distance;

            nearestOreRock =
                oreRock;
        }

        return nearestOreRock;
    }

    private void ProcessTerrainDrilling(
        VoxelTerrain terrain,
        RaycastHit terrainHit)
    {
        bool changedTarget =
            !trackingTerrain ||
            trackedTerrain != terrain ||
            Vector3.Distance(
                trackedTerrainPoint,
                terrainHit.point) >
            terrainAimTolerance;

        if (changedTarget)
        {
            BeginTrackingTerrain(
                terrain,
                terrainHit.point);

            return;
        }

        if (!terrainDrillWarmedUp)
        {
            float heldDuration =
                Time.time - terrainHoldStartTime;

            if (heldDuration <
                terrainWarmupSeconds)
            {
                return;
            }

            terrainDrillWarmedUp = true;
            nextTerrainBiteTime = Time.time;
        }

        if (Time.time < nextTerrainBiteTime)
        {
            return;
        }

        nextTerrainBiteTime =
            Time.time + terrainSecondsBetweenBites;

        Vector3 miningCentre =
            terrainHit.point -
            terrainHit.normal *
            (
                terrainBrushRadius *
                terrainPushIntoSurface
            );

        terrain.MineSphere(
            miningCentre,
            terrainBrushRadius,
            terrainStrengthPerBite);

        // Follow the changing terrain surface without completely
        // restarting the warm-up after every successful bite.
        trackedTerrainPoint =
            Vector3.Lerp(
                trackedTerrainPoint,
                terrainHit.point,
                0.5f);
    }

    private void BeginTrackingTerrain(
        VoxelTerrain terrain,
        Vector3 terrainPoint)
    {
        trackedTerrain = terrain;
        trackedTerrainPoint = terrainPoint;

        terrainHoldStartTime = Time.time;
        nextTerrainBiteTime = Time.time;

        trackingTerrain = true;
        terrainDrillWarmedUp = false;
    }

    private void ResetTerrainDrilling()
    {
        trackedTerrain = null;
        trackingTerrain = false;
        terrainDrillWarmedUp = false;

        terrainHoldStartTime = 0f;
        nextTerrainBiteTime = 0f;
    }
}