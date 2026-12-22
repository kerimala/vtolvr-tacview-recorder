using System;

namespace VTOLVRTacviewSPRecorder.Core;

/// <summary>
/// Optional instruments for one successful player pose. Zero is a reading,
/// null means unavailable. Quantize once, before comparing or formatting.
/// </summary>
internal readonly struct OwnshipTelemetry
{
    public OwnshipTelemetry(
        ulong objectId,
        double? indicatedAirspeed = null,
        double? trueAirspeed = null,
        double? angleOfAttack = null,
        double? verticalG = null,
        double? fuelLiters = null,
        double? fuelKilograms = null,
        bool? onGround = null,
        bool? gearDown = null,
        bool? hookDown = null)
    {
        ObjectId = objectId;
        IndicatedAirspeed = Reading(indicatedAirspeed, 1, 0);
        TrueAirspeed = Reading(trueAirspeed, 1, 0);
        AngleOfAttack = Reading(angleOfAttack, 1, -180, 180);
        VerticalG = Reading(verticalG, 2);
        FuelLiters = Reading(fuelLiters, 0, 0);
        FuelKilograms = Reading(fuelKilograms, 0, 0);
        OnGround = onGround;
        GearDown = gearDown;
        HookDown = hookDown;
    }

    public ulong ObjectId { get; }
    public double? IndicatedAirspeed { get; }
    public double? TrueAirspeed { get; }
    public double? AngleOfAttack { get; }
    public double? VerticalG { get; }
    public double? FuelLiters { get; }
    public double? FuelKilograms { get; }
    public bool? OnGround { get; }
    public bool? GearDown { get; }
    public bool? HookDown { get; }

    private static double? Reading(
        double? value, int decimals, double minimum = double.MinValue, double maximum = double.MaxValue)
    {
        if (!value.HasValue || double.IsNaN(value.Value) ||
            value.Value < minimum || value.Value > maximum)
        {
            return null;
        }

        double rounded = Math.Round(value.Value, decimals, MidpointRounding.AwayFromZero);
        return rounded == 0 ? 0 : rounded;
    }
}
