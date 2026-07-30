using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// V0 destructible terrain prototype.
///
/// The terrain is stored as a 3D field of density samples:
///     density >= SurfaceLevel = solid ground
///     density <  SurfaceLevel = empty space
///
/// MarchingTetrahedraMesher converts that invisible field into a triangle mesh.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public sealed class VoxelTerrain : MonoBehaviour
{
    [Header("Density field")]
    [SerializeField, Min(3)] private int width = 48;
    [SerializeField, Min(3)] private int height = 14;
    [SerializeField, Min(3)] private int depth = 48;
    [SerializeField, Min(0.1f)] private float voxelSize = 1f;
    [SerializeField] private float surfaceLevel = 0f;

    [Header("Initial ground")]
    [SerializeField, Min(0.1f)] private float groundHeight = 5.5f;
    [SerializeField, Min(0.001f)] private float noiseScale = 0.07f;
    [SerializeField, Min(0f)] private float surfaceVariation = 0.65f;
    [SerializeField] private int seed = 12345;

    private float[,,] density;
    private Mesh terrainMesh;
    private MeshFilter meshFilter;
    private MeshCollider meshCollider;

    public float VoxelSize => voxelSize;
    public float SurfaceLevel => surfaceLevel;
    public bool IsReady => density != null;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();

        terrainMesh = new Mesh
        {
            name = "Voxel Terrain V0 Mesh",
            indexFormat = IndexFormat.UInt32
        };

        terrainMesh.MarkDynamic();
        meshFilter.sharedMesh = terrainMesh;
    }

    private void Start()
    {
        RegenerateTerrain();
    }

    private void OnDestroy()
    {
        if (terrainMesh == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(terrainMesh);
        }
        else
        {
            DestroyImmediate(terrainMesh);
        }
    }

    [ContextMenu("Regenerate Terrain")]
    public void RegenerateTerrain()
    {
        ValidateSettings();

        density = new float[width, height, depth];

        FillInitialDensity();
        RebuildMesh();
    }

    [ContextMenu("Use Wide Flat Ground Preset")]
    private void UseWideFlatGroundPreset()
    {
        width = 48;
        height = 14;
        depth = 48;

        voxelSize = 1f;
        groundHeight = 5.5f;
        noiseScale = 0.07f;
        surfaceVariation = 0.65f;

        if (Application.isPlaying)
        {
            RegenerateTerrain();
        }
    }

    /// <summary>
    /// Finds the highest terrain surface beneath the supplied world position.
    ///
    /// The supplied X and Z position are preserved. Only the surface Y position
    /// is calculated.
    /// </summary>
    public bool TryGetHighestSurfacePoint(
        Vector3 worldPosition,
        out Vector3 worldSurfacePoint)
    {
        worldSurfacePoint = default;

        if (density == null)
        {
            return false;
        }

        Vector3 localPosition =
            transform.InverseTransformPoint(worldPosition);

        Vector3 gridPosition =
            LocalPositionToGrid(localPosition);

        if (gridPosition.x < 1f ||
            gridPosition.x > width - 2 ||
            gridPosition.z < 1f ||
            gridPosition.z > depth - 2)
        {
            return false;
        }

        int sampleX = Mathf.Clamp(
            Mathf.RoundToInt(gridPosition.x),
            1,
            width - 2);

        int sampleZ = Mathf.Clamp(
            Mathf.RoundToInt(gridPosition.z),
            1,
            depth - 2);

        // Start at the top and find the first transition
        // from empty space into solid terrain.
        for (int y = height - 2; y >= 0; y--)
        {
            float lowerDensity =
                density[sampleX, y, sampleZ];

            float upperDensity =
                density[sampleX, y + 1, sampleZ];

            bool lowerIsSolid =
                lowerDensity >= surfaceLevel;

            bool upperIsEmpty =
                upperDensity < surfaceLevel;

            if (!lowerIsSolid || !upperIsEmpty)
            {
                continue;
            }

            float difference =
                upperDensity - lowerDensity;

            float interpolation;

            if (Mathf.Abs(difference) < 0.0001f)
            {
                interpolation = 0f;
            }
            else
            {
                interpolation =
                    (surfaceLevel - lowerDensity) / difference;
            }

            interpolation =
                Mathf.Clamp01(interpolation);

            float localSurfaceY = Mathf.Lerp(
                y * voxelSize,
                (y + 1) * voxelSize,
                interpolation);

            Vector3 localSurfacePoint = new Vector3(
                localPosition.x,
                localSurfaceY,
                localPosition.z);

            worldSurfacePoint =
                transform.TransformPoint(localSurfacePoint);

            return true;
        }

        return false;
    }

    public void MineSphere(
        Vector3 worldCentre,
        float worldRadius,
        float strength)
    {
        if (density == null ||
            worldRadius <= 0f ||
            strength <= 0f)
        {
            return;
        }

        Vector3 localCentre =
            transform.InverseTransformPoint(worldCentre);

        Vector3 gridCentre =
            LocalPositionToGrid(localCentre);

        float gridRadius =
            worldRadius / voxelSize;

        int minimumX = Mathf.Max(
            0,
            Mathf.FloorToInt(gridCentre.x - gridRadius));

        int maximumX = Mathf.Min(
            width - 1,
            Mathf.CeilToInt(gridCentre.x + gridRadius));

        int minimumY = Mathf.Max(
            0,
            Mathf.FloorToInt(gridCentre.y - gridRadius));

        int maximumY = Mathf.Min(
            height - 1,
            Mathf.CeilToInt(gridCentre.y + gridRadius));

        int minimumZ = Mathf.Max(
            0,
            Mathf.FloorToInt(gridCentre.z - gridRadius));

        int maximumZ = Mathf.Min(
            depth - 1,
            Mathf.CeilToInt(gridCentre.z + gridRadius));

        bool changedAnySample = false;

        for (int x = minimumX; x <= maximumX; x++)
        {
            for (int y = minimumY; y <= maximumY; y++)
            {
                for (int z = minimumZ; z <= maximumZ; z++)
                {
                    Vector3 samplePosition =
                        GridToLocalPosition(x, y, z);

                    float distance =
                        Vector3.Distance(samplePosition, localCentre);

                    if (distance > worldRadius)
                    {
                        continue;
                    }

                    float influence =
                        1f - distance / worldRadius;

                    density[x, y, z] -=
                        strength * influence;

                    changedAnySample = true;
                }
            }
        }

        if (changedAnySample)
        {
            RebuildMesh();
        }
    }

    private void FillInitialDensity()
    {
        float seedOffset =
            seed * 0.0137f;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                for (int z = 0; z < depth; z++)
                {
                    if (IsBoundarySample(x, y, z))
                    {
                        density[x, y, z] =
                            surfaceLevel - 1f;

                        continue;
                    }

                    float localX =
                        (x - (width - 1) * 0.5f) * voxelSize;

                    float localZ =
                        (z - (depth - 1) * 0.5f) * voxelSize;

                    float broadNoise = Mathf.PerlinNoise(
                        (localX + seedOffset) * noiseScale,
                        (localZ + seedOffset) * noiseScale);

                    broadNoise =
                        (broadNoise - 0.5f) * 2f;

                    float detailNoise = Mathf.PerlinNoise(
                        (localX - seedOffset) * noiseScale * 2.5f,
                        (localZ + seedOffset) * noiseScale * 2.5f);

                    detailNoise =
                        (detailNoise - 0.5f) * 2f;

                    float heightVariation =
                        (
                            broadNoise * 0.75f +
                            detailNoise * 0.25f
                        )
                        * surfaceVariation;

                    float terrainSurfaceHeight =
                        groundHeight + heightVariation;

                    float sampleHeight =
                        y * voxelSize;

                    density[x, y, z] =
                        terrainSurfaceHeight - sampleHeight;
                }
            }
        }
    }

    private void RebuildMesh()
    {
        List<Vector3> vertices =
            new List<Vector3>();

        List<int> triangles =
            new List<int>();

        MarchingTetrahedraMesher.Build(
            density,
            surfaceLevel,
            GridToLocalPosition,
            vertices,
            triangles);

        terrainMesh.Clear();

        terrainMesh.SetVertices(vertices);
        terrainMesh.SetTriangles(triangles, 0, true);

        terrainMesh.RecalculateNormals();
        terrainMesh.RecalculateBounds();

        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = terrainMesh;
    }

    private Vector3 GridToLocalPosition(
        int x,
        int y,
        int z)
    {
        float centredX =
            x - (width - 1) * 0.5f;

        float centredZ =
            z - (depth - 1) * 0.5f;

        return new Vector3(
            centredX * voxelSize,
            y * voxelSize,
            centredZ * voxelSize);
    }

    private Vector3 LocalPositionToGrid(
        Vector3 localPosition)
    {
        return new Vector3(
            localPosition.x / voxelSize +
            (width - 1) * 0.5f,

            localPosition.y / voxelSize,

            localPosition.z / voxelSize +
            (depth - 1) * 0.5f);
    }

    private bool IsBoundarySample(
        int x,
        int y,
        int z)
    {
        return
            x == 0 ||
            x == width - 1 ||
            y == 0 ||
            y == height - 1 ||
            z == 0 ||
            z == depth - 1;
    }

    private void ValidateSettings()
    {
        width = Mathf.Max(3, width);
        height = Mathf.Max(3, height);
        depth = Mathf.Max(3, depth);

        voxelSize =
            Mathf.Max(0.1f, voxelSize);

        groundHeight = Mathf.Clamp(
            groundHeight,
            voxelSize,
            Mathf.Max(
                voxelSize,
                (height - 2) * voxelSize));

        noiseScale =
            Mathf.Max(0.001f, noiseScale);

        surfaceVariation =
            Mathf.Max(0f, surfaceVariation);
    }
}