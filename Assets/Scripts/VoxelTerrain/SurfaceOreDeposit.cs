using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generates a roughly spherical cluster of individual ore rocks.
///
/// The deposit automatically positions itself so that a small upper
/// cap remains visible above the terrain while most rocks stay buried.
/// </summary>
[DisallowMultipleComponent]
public sealed class SurfaceOreDeposit : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] private VoxelTerrain terrain;

    [Tooltip("How large the complete underground deposit is.")]
    [SerializeField, Min(0.5f)]
    private float depositRadius = 2.8f;

    [Tooltip("How much of the deposit rises above the ground.")]
    [SerializeField, Min(0.05f)]
    private float exposedCapHeight = 0.7f;

    [Header("Ore")]
    [SerializeField] private string oreName = "Iron";

    [SerializeField, Min(1)]
    private int totalOre = 240;

    [SerializeField, Min(1)]
    private int orePerMiningPulse = 5;

    [Header("Rock cluster")]
    [SerializeField, Range(4, 80)]
    private int rockCount = 24;

    [SerializeField, Range(1, 12)]
    private int guaranteedSurfaceRocks = 5;

    [SerializeField, Min(0.1f)]
    private float minimumRockSize = 0.45f;

    [SerializeField, Min(0.1f)]
    private float maximumRockSize = 0.95f;

    [SerializeField]
    private int generationSeed = 8912;

    [Header("Appearance")]
    [SerializeField] private Material oreMaterial;

    private readonly List<OreRock> generatedRocks =
        new List<OreRock>();

    private Material generatedFallbackMaterial;
    private int remainingOre;

    public int OrePerMiningPulse =>
        orePerMiningPulse;

    public int RemainingOre =>
        remainingOre;

    private IEnumerator Start()
    {
        if (terrain == null)
        {
            terrain =
                FindFirstObjectByType<VoxelTerrain>();
        }

        if (terrain == null)
        {
            Debug.LogWarning(
                "SurfaceOreDeposit could not find a VoxelTerrain.",
                this);

            yield break;
        }

        while (!terrain.IsReady)
        {
            yield return null;
        }

        GenerateDeposit();
    }

    private void OnDestroy()
    {
        if (generatedFallbackMaterial == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(generatedFallbackMaterial);
        }
        else
        {
            DestroyImmediate(generatedFallbackMaterial);
        }
    }

    [ContextMenu("Generate Deposit During Play Mode")]
    public void GenerateDeposit()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "Enter Play Mode before generating the runtime ore deposit.",
                this);

            return;
        }

        ValidateSettings();
        ClearGeneratedRocks();

        if (!terrain.TryGetHighestSurfacePoint(
                transform.position,
                out Vector3 surfacePoint))
        {
            Debug.LogWarning(
                "The ore deposit is outside the voxel terrain.",
                this);

            return;
        }

        transform.rotation =
            terrain.transform.rotation;

        Vector3 terrainUp =
            terrain.transform.up;

        transform.position =
            surfacePoint -
            terrainUp * (depositRadius - exposedCapHeight);

        remainingOre =
            totalOre;

        System.Random random =
            new System.Random(generationSeed);

        Material materialToUse =
            GetOreMaterial();

        int rocksAtSurface = Mathf.Min(
            guaranteedSurfaceRocks,
            rockCount);

        int baseOrePerRock =
            totalOre / rockCount;

        int leftoverOre =
            totalOre % rockCount;

        for (int index = 0; index < rockCount; index++)
        {
            bool shouldBeVisibleAtSurface =
                index < rocksAtSurface;

            Vector3 localPosition;

            if (shouldBeVisibleAtSurface)
            {
                localPosition =
                    CreateSurfaceRockPosition(random);
            }
            else
            {
                localPosition =
                    CreateBuriedRockPosition(random);
            }

            float baseSize = NextFloat(
                random,
                minimumRockSize,
                maximumRockSize);

            Vector3 rockScale = new Vector3(
                baseSize * NextFloat(random, 0.75f, 1.3f),
                baseSize * NextFloat(random, 0.75f, 1.35f),
                baseSize * NextFloat(random, 0.75f, 1.3f));

            Quaternion rockRotation =
                Quaternion.Euler(
                    NextFloat(random, 0f, 360f),
                    NextFloat(random, 0f, 360f),
                    NextFloat(random, 0f, 360f));

            int oreInsideRock =
                baseOrePerRock;

            if (index < leftoverOre)
            {
                oreInsideRock++;
            }

            CreateOreRock(
                index,
                localPosition,
                rockScale,
                rockRotation,
                oreInsideRock,
                materialToUse);
        }

        Debug.Log(
            $"Generated {oreName} surface deposit with " +
            $"{rockCount} rocks and {remainingOre} total ore.",
            this);
    }

    public void ReportOreMined(
        int amountMined)
    {
        remainingOre =
            Mathf.Max(
                0,
                remainingOre - amountMined);

        Debug.Log(
            $"Mined {amountMined} {oreName}. " +
            $"Deposit remaining: {remainingOre}.",
            this);

        if (remainingOre <= 0)
        {
            Debug.Log(
                $"{oreName} deposit depleted.",
                this);
        }
    }

    public void ReportRockDepleted(
        OreRock depletedRock)
    {
        generatedRocks.Remove(
            depletedRock);
    }

    private void CreateOreRock(
        int index,
        Vector3 localPosition,
        Vector3 localScale,
        Quaternion localRotation,
        int oreAmount,
        Material materialToUse)
    {
        GameObject rockObject =
            GameObject.CreatePrimitive(
                PrimitiveType.Sphere);

        rockObject.name =
            $"{oreName} Ore Rock {index + 1}";

        rockObject.transform.SetParent(
            transform,
            false);

        rockObject.transform.localPosition =
            localPosition;

        rockObject.transform.localRotation =
            localRotation;

        rockObject.transform.localScale =
            localScale;

        MeshRenderer rockRenderer =
            rockObject.GetComponent<MeshRenderer>();

        rockRenderer.sharedMaterial =
            materialToUse;

        OreRock oreRock =
            rockObject.AddComponent<OreRock>();

        oreRock.Initialize(
            this,
            oreAmount);

        generatedRocks.Add(
            oreRock);
    }

    private Vector3 CreateSurfaceRockPosition(
        System.Random random)
    {
        float localSurfaceHeight =
            depositRadius - exposedCapHeight;

        float minimumY =
            localSurfaceHeight - 0.1f;

        float maximumY =
            depositRadius -
            minimumRockSize * 0.25f;

        float localY = NextFloat(
            random,
            minimumY,
            maximumY);

        float maximumHorizontalDistance =
            Mathf.Sqrt(
                Mathf.Max(
                    0f,
                    depositRadius * depositRadius -
                    localY * localY));

        maximumHorizontalDistance *=
            0.75f;

        float angle =
            NextFloat(
                random,
                0f,
                Mathf.PI * 2f);

        float distance =
            Mathf.Sqrt(
                NextFloat(random, 0f, 1f))
            * maximumHorizontalDistance;

        return new Vector3(
            Mathf.Cos(angle) * distance,
            localY,
            Mathf.Sin(angle) * distance);
    }

    private Vector3 CreateBuriedRockPosition(
        System.Random random)
    {
        Vector3 randomPoint =
            RandomInsideUnitSphere(random);

        return randomPoint *
               depositRadius *
               0.86f;
    }

    private static Vector3 RandomInsideUnitSphere(
        System.Random random)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            Vector3 candidate = new Vector3(
                NextFloat(random, -1f, 1f),
                NextFloat(random, -1f, 1f),
                NextFloat(random, -1f, 1f));

            if (candidate.sqrMagnitude <= 1f)
            {
                return candidate;
            }
        }

        return Vector3.zero;
    }

    private Material GetOreMaterial()
    {
        if (oreMaterial != null)
        {
            return oreMaterial;
        }

        if (generatedFallbackMaterial != null)
        {
            return generatedFallbackMaterial;
        }

        Shader shader =
            Shader.Find(
                "Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader =
                Shader.Find("Standard");
        }

        generatedFallbackMaterial =
            new Material(shader)
            {
                name = "Runtime Iron Ore Material"
            };

        Color ironColour =
            new Color(
                0.32f,
                0.20f,
                0.15f,
                1f);

        if (generatedFallbackMaterial.HasProperty("_BaseColor"))
        {
            generatedFallbackMaterial.SetColor(
                "_BaseColor",
                ironColour);
        }
        else
        {
            generatedFallbackMaterial.color =
                ironColour;
        }

        if (generatedFallbackMaterial.HasProperty("_Metallic"))
        {
            generatedFallbackMaterial.SetFloat(
                "_Metallic",
                0.65f);
        }

        if (generatedFallbackMaterial.HasProperty("_Smoothness"))
        {
            generatedFallbackMaterial.SetFloat(
                "_Smoothness",
                0.3f);
        }

        return generatedFallbackMaterial;
    }

    private void ClearGeneratedRocks()
    {
        generatedRocks.Clear();

        for (int childIndex =
                 transform.childCount - 1;
             childIndex >= 0;
             childIndex--)
        {
            GameObject child =
                transform.GetChild(childIndex).gameObject;

            child.SetActive(false);
            Destroy(child);
        }
    }

    private void ValidateSettings()
    {
        depositRadius =
            Mathf.Max(
                0.5f,
                depositRadius);

        exposedCapHeight =
            Mathf.Clamp(
                exposedCapHeight,
                0.05f,
                depositRadius);

        rockCount =
            Mathf.Max(
                4,
                rockCount);

        guaranteedSurfaceRocks =
            Mathf.Clamp(
                guaranteedSurfaceRocks,
                1,
                rockCount);

        totalOre =
            Mathf.Max(
                rockCount,
                totalOre);

        orePerMiningPulse =
            Mathf.Max(
                1,
                orePerMiningPulse);

        minimumRockSize =
            Mathf.Max(
                0.1f,
                minimumRockSize);

        maximumRockSize =
            Mathf.Max(
                minimumRockSize,
                maximumRockSize);
    }

    private static float NextFloat(
        System.Random random,
        float minimum,
        float maximum)
    {
        return Mathf.Lerp(
            minimum,
            maximum,
            (float)random.NextDouble());
    }
}