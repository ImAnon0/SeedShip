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
    [SerializeField, Min(3)] private int width = 32;
    [SerializeField, Min(3)] private int height = 20;
    [SerializeField, Min(3)] private int depth = 32;
    [SerializeField, Min(0.1f)] private float voxelSize = 1f;
    [SerializeField] private float surfaceLevel = 0f;

    [Header("Initial mound")]
    [SerializeField, Min(1f)] private float moundRadius = 14f;
    [SerializeField, Min(0f)] private float moundHeight = 13f;
    [SerializeField] private float baseHeight = -1.5f;
    [SerializeField, Min(0.001f)] private float noiseScale = 0.12f;
    [SerializeField, Min(0f)] private float noiseStrength = 1.25f;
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

    /// <summary>
    /// Recreates the original density field and rebuilds the mesh.
    /// Useful while tuning V0 values in the Inspector.
    /// </summary>
    [ContextMenu("Regenerate Terrain")]
    public void RegenerateTerrain()
    {
        ValidateSettings();
        density = new float[width, height, depth];
        FillInitialDensity();
        RebuildMesh();
    }

    /// <summary>
    /// Removes density from a spherical area in world space.
    /// A larger strength removes more terrain per mining pulse.
    /// </summary>
    public void MineSphere(Vector3 worldCentre, float worldRadius, float strength)
    {
        if (density == null || worldRadius <= 0f || strength <= 0f)
        {
            return;
        }

        Vector3 localCentre = transform.InverseTransformPoint(worldCentre);
        Vector3 gridCentre = LocalPositionToGrid(localCentre);
        float gridRadius = worldRadius / voxelSize;

        int minimumX = Mathf.Max(0, Mathf.FloorToInt(gridCentre.x - gridRadius));
        int maximumX = Mathf.Min(width - 1, Mathf.CeilToInt(gridCentre.x + gridRadius));
        int minimumY = Mathf.Max(0, Mathf.FloorToInt(gridCentre.y - gridRadius));
        int maximumY = Mathf.Min(height - 1, Mathf.CeilToInt(gridCentre.y + gridRadius));
        int minimumZ = Mathf.Max(0, Mathf.FloorToInt(gridCentre.z - gridRadius));
        int maximumZ = Mathf.Min(depth - 1, Mathf.CeilToInt(gridCentre.z + gridRadius));

        bool changedAnySample = false;

        for (int x = minimumX; x <= maximumX; x++)
        {
            for (int y = minimumY; y <= maximumY; y++)
            {
                for (int z = minimumZ; z <= maximumZ; z++)
                {
                    Vector3 samplePosition = GridToLocalPosition(x, y, z);
                    float distance = Vector3.Distance(samplePosition, localCentre);

                    if (distance > worldRadius)
                    {
                        continue;
                    }

                    float influence = 1f - (distance / worldRadius);
                    density[x, y, z] -= strength * influence;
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
        float centreX = (width - 1) * 0.5f;
        float centreZ = (depth - 1) * 0.5f;
        float seedOffset = seed * 0.0137f;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                for (int z = 0; z < depth; z++)
                {
                    // Keeping the outside sample layer empty closes the generated mesh.
                    if (IsBoundarySample(x, y, z))
                    {
                        density[x, y, z] = surfaceLevel - 1f;
                        continue;
                    }

                    float localX = (x - centreX) * voxelSize;
                    float localZ = (z - centreZ) * voxelSize;
                    float horizontalDistance = Mathf.Sqrt(localX * localX + localZ * localZ);

                    float moundAmount = Mathf.Clamp01(1f - horizontalDistance / moundRadius);
                    // SmoothStep removes the obvious straight cone profile.
                    moundAmount = moundAmount * moundAmount * (3f - 2f * moundAmount);

                    float noise = Mathf.PerlinNoise(
                        (x + seedOffset) * noiseScale,
                        (z + seedOffset) * noiseScale);
                    noise = (noise - 0.5f) * 2f * noiseStrength;

                    float terrainSurfaceHeight = baseHeight + moundAmount * moundHeight + noise;
                    float sampleHeight = y * voxelSize;

                    density[x, y, z] = terrainSurfaceHeight - sampleHeight;
                }
            }
        }
    }

    private void RebuildMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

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

        // Assigning null first forces Unity to cook collision from the changed mesh.
        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = terrainMesh;
    }

    private Vector3 GridToLocalPosition(int x, int y, int z)
    {
        float centredX = x - (width - 1) * 0.5f;
        float centredZ = z - (depth - 1) * 0.5f;
        return new Vector3(centredX * voxelSize, y * voxelSize, centredZ * voxelSize);
    }

    private Vector3 LocalPositionToGrid(Vector3 localPosition)
    {
        return new Vector3(
            localPosition.x / voxelSize + (width - 1) * 0.5f,
            localPosition.y / voxelSize,
            localPosition.z / voxelSize + (depth - 1) * 0.5f);
    }

    private bool IsBoundarySample(int x, int y, int z)
    {
        return x == 0 || x == width - 1 ||
               y == 0 || y == height - 1 ||
               z == 0 || z == depth - 1;
    }

    private void ValidateSettings()
    {
        width = Mathf.Max(3, width);
        height = Mathf.Max(3, height);
        depth = Mathf.Max(3, depth);
        voxelSize = Mathf.Max(0.1f, voxelSize);
        moundRadius = Mathf.Max(voxelSize, moundRadius);
        moundHeight = Mathf.Max(0f, moundHeight);
        noiseScale = Mathf.Max(0.001f, noiseScale);
        noiseStrength = Mathf.Max(0f, noiseStrength);
    }
}
