using UnityEngine;

public sealed class ExteriorAtmosphereRegion
{
    public float PressureKPa { get; }

    public float OxygenFraction { get; }

    public ExteriorAtmosphereRegion(
        float pressureKPa,
        float oxygenFraction)
    {
        PressureKPa =
            Mathf.Max(0f, pressureKPa);

        OxygenFraction =
            Mathf.Clamp01(oxygenFraction);
    }
}