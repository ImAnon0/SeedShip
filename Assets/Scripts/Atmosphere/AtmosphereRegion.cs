using System.Collections.Generic;
using UnityEngine;

public class AtmosphereRegion
{
    public int DebugId { get; }

    public HashSet<Vector3Int> Cells { get; }

    public bool IsSealed { get; }

    public float Volume { get; }

    public float PressureKPa { get; private set; }

    public float OxygenFraction { get; private set; }

    public float GasUnits =>
        PressureKPa * Volume;

    public float OxygenUnits =>
        GasUnits * OxygenFraction;

    public AtmosphereRegion(
        int id,
        HashSet<Vector3Int> incomingCells,
        bool isSealed,
        float volume,
        float pressureKPa,
        float oxygenFraction)
    {
        DebugId = id;

        Cells =
            new HashSet<Vector3Int>(
                incomingCells);

        IsSealed = isSealed;
        Volume = volume;

        SetAtmosphere(
            pressureKPa,
            oxygenFraction);
    }

    public void SetAtmosphere(
        float pressureKPa,
        float oxygenFraction)
    {
        PressureKPa =
            Mathf.Max(0f, pressureKPa);

        OxygenFraction =
            Mathf.Clamp01(oxygenFraction);
    }
}