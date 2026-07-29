using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Converts a scalar density field into triangles.
///
/// V0 uses marching tetrahedra rather than the full Marching Cubes lookup table.
/// Every cube is split into six tetrahedra; each tetrahedron has only a few
/// possible solid/empty arrangements, which keeps this first implementation
/// small enough to inspect and study.
/// </summary>
public static class MarchingTetrahedraMesher
{
    private static readonly Vector3Int[] CubeCornerOffsets =
    {
        new Vector3Int(0, 0, 0),
        new Vector3Int(1, 0, 0),
        new Vector3Int(1, 0, 1),
        new Vector3Int(0, 0, 1),
        new Vector3Int(0, 1, 0),
        new Vector3Int(1, 1, 0),
        new Vector3Int(1, 1, 1),
        new Vector3Int(0, 1, 1)
    };

    // Six tetrahedra sharing the cube's 0 -> 6 diagonal.
    private static readonly int[,] Tetrahedra =
    {
        { 0, 5, 1, 6 },
        { 0, 1, 2, 6 },
        { 0, 2, 3, 6 },
        { 0, 3, 7, 6 },
        { 0, 7, 4, 6 },
        { 0, 4, 5, 6 }
    };

    public static void Build(
        float[,,] density,
        float surfaceLevel,
        Func<int, int, int, Vector3> gridToLocalPosition,
        List<Vector3> vertices,
        List<int> triangles)
    {
        if (density == null)
        {
            throw new ArgumentNullException(nameof(density));
        }

        if (gridToLocalPosition == null)
        {
            throw new ArgumentNullException(nameof(gridToLocalPosition));
        }

        int width = density.GetLength(0);
        int height = density.GetLength(1);
        int depth = density.GetLength(2);

        Vector3[] cubePositions = new Vector3[8];
        float[] cubeDensities = new float[8];
        Vector3[] tetraPositions = new Vector3[4];
        float[] tetraDensities = new float[4];
        int[] insideCorners = new int[4];
        int[] outsideCorners = new int[4];

        for (int x = 0; x < width - 1; x++)
        {
            for (int y = 0; y < height - 1; y++)
            {
                for (int z = 0; z < depth - 1; z++)
                {
                    ReadCube(
                        x,
                        y,
                        z,
                        density,
                        gridToLocalPosition,
                        cubePositions,
                        cubeDensities);

                    for (int tetrahedronIndex = 0; tetrahedronIndex < 6; tetrahedronIndex++)
                    {
                        for (int corner = 0; corner < 4; corner++)
                        {
                            int cubeCorner = Tetrahedra[tetrahedronIndex, corner];
                            tetraPositions[corner] = cubePositions[cubeCorner];
                            tetraDensities[corner] = cubeDensities[cubeCorner];
                        }

                        PolygoniseTetrahedron(
                            tetraPositions,
                            tetraDensities,
                            surfaceLevel,
                            insideCorners,
                            outsideCorners,
                            vertices,
                            triangles);
                    }
                }
            }
        }
    }

    private static void ReadCube(
        int cubeX,
        int cubeY,
        int cubeZ,
        float[,,] density,
        Func<int, int, int, Vector3> gridToLocalPosition,
        Vector3[] positions,
        float[] densities)
    {
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3Int offset = CubeCornerOffsets[corner];
            int sampleX = cubeX + offset.x;
            int sampleY = cubeY + offset.y;
            int sampleZ = cubeZ + offset.z;

            positions[corner] = gridToLocalPosition(sampleX, sampleY, sampleZ);
            densities[corner] = density[sampleX, sampleY, sampleZ];
        }
    }

    private static void PolygoniseTetrahedron(
        Vector3[] positions,
        float[] densities,
        float surfaceLevel,
        int[] inside,
        int[] outside,
        List<Vector3> vertices,
        List<int> triangles)
    {
        int insideCount = 0;
        int outsideCount = 0;

        for (int corner = 0; corner < 4; corner++)
        {
            if (densities[corner] >= surfaceLevel)
            {
                inside[insideCount++] = corner;
            }
            else
            {
                outside[outsideCount++] = corner;
            }
        }

        if (insideCount == 0 || insideCount == 4)
        {
            return;
        }

        if (insideCount == 1)
        {
            int solid = inside[0];
            Vector3 first = Interpolate(
                positions[solid], positions[outside[0]],
                densities[solid], densities[outside[0]], surfaceLevel);
            Vector3 second = Interpolate(
                positions[solid], positions[outside[1]],
                densities[solid], densities[outside[1]], surfaceLevel);
            Vector3 third = Interpolate(
                positions[solid], positions[outside[2]],
                densities[solid], densities[outside[2]], surfaceLevel);

            Vector3 outsideCentre = Average(
                positions[outside[0]],
                positions[outside[1]],
                positions[outside[2]]);
            Vector3 outwardDirection = outsideCentre - positions[solid];

            AddTriangle(first, second, third, outwardDirection, vertices, triangles);
            return;
        }

        if (insideCount == 3)
        {
            int empty = outside[0];
            Vector3 first = Interpolate(
                positions[empty], positions[inside[0]],
                densities[empty], densities[inside[0]], surfaceLevel);
            Vector3 second = Interpolate(
                positions[empty], positions[inside[1]],
                densities[empty], densities[inside[1]], surfaceLevel);
            Vector3 third = Interpolate(
                positions[empty], positions[inside[2]],
                densities[empty], densities[inside[2]], surfaceLevel);

            Vector3 insideCentre = Average(
                positions[inside[0]],
                positions[inside[1]],
                positions[inside[2]]);
            Vector3 outwardDirection = positions[empty] - insideCentre;

            AddTriangle(first, second, third, outwardDirection, vertices, triangles);
            return;
        }

        // Two solid and two empty corners produce a four-point surface.
        int solidA = inside[0];
        int solidB = inside[1];
        int emptyA = outside[0];
        int emptyB = outside[1];

        Vector3 solidAToEmptyA = Interpolate(
            positions[solidA], positions[emptyA],
            densities[solidA], densities[emptyA], surfaceLevel);
        Vector3 solidAToEmptyB = Interpolate(
            positions[solidA], positions[emptyB],
            densities[solidA], densities[emptyB], surfaceLevel);
        Vector3 solidBToEmptyA = Interpolate(
            positions[solidB], positions[emptyA],
            densities[solidB], densities[emptyA], surfaceLevel);
        Vector3 solidBToEmptyB = Interpolate(
            positions[solidB], positions[emptyB],
            densities[solidB], densities[emptyB], surfaceLevel);

        Vector3 solidCentre = (positions[solidA] + positions[solidB]) * 0.5f;
        Vector3 emptyCentre = (positions[emptyA] + positions[emptyB]) * 0.5f;
        Vector3 outward = emptyCentre - solidCentre;

        AddTriangle(
            solidAToEmptyA,
            solidAToEmptyB,
            solidBToEmptyB,
            outward,
            vertices,
            triangles);
        AddTriangle(
            solidAToEmptyA,
            solidBToEmptyB,
            solidBToEmptyA,
            outward,
            vertices,
            triangles);
    }

    private static Vector3 Interpolate(
        Vector3 firstPosition,
        Vector3 secondPosition,
        float firstDensity,
        float secondDensity,
        float surfaceLevel)
    {
        float densityDifference = secondDensity - firstDensity;
        if (Mathf.Abs(densityDifference) < 0.00001f)
        {
            return (firstPosition + secondPosition) * 0.5f;
        }

        float interpolation = (surfaceLevel - firstDensity) / densityDifference;
        return Vector3.Lerp(firstPosition, secondPosition, Mathf.Clamp01(interpolation));
    }

    private static void AddTriangle(
        Vector3 first,
        Vector3 second,
        Vector3 third,
        Vector3 outwardDirection,
        List<Vector3> vertices,
        List<int> triangles)
    {
        Vector3 normal = Vector3.Cross(second - first, third - first);
        if (normal.sqrMagnitude < 0.0000001f)
        {
            return;
        }

        if (Vector3.Dot(normal, outwardDirection) < 0f)
        {
            (second, third) = (third, second);
        }

        int startingIndex = vertices.Count;
        vertices.Add(first);
        vertices.Add(second);
        vertices.Add(third);

        triangles.Add(startingIndex);
        triangles.Add(startingIndex + 1);
        triangles.Add(startingIndex + 2);
    }

    private static Vector3 Average(Vector3 first, Vector3 second, Vector3 third)
    {
        return (first + second + third) / 3f;
    }
}
