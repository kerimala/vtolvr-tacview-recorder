using System;

namespace VTOLVRTacviewSPRecorder.Core;

/// <summary>Angles in degrees, relative to the emitting object's recorded pose.</summary>
internal readonly struct BeamDirection
{
    private BeamDirection(double azimuth, double elevation)
    {
        Azimuth = azimuth;
        Elevation = elevation;
    }

    public double Azimuth { get; }
    public double Elevation { get; }

    // Unity local X is right, Y is up and Z is forward. Do not subtract
    // headings: a banked aircraft's horizontal sweep changes world elevation.
    public static BeamDirection? FromLocal(double right, double up, double forward)
    {
        double horizontal = Math.Sqrt(right * right + forward * forward);
        double magnitude = Math.Sqrt(horizontal * horizontal + up * up);
        if (!(magnitude > 1e-6) || double.IsInfinity(magnitude))
        {
            return null;
        }

        double azimuth = horizontal < magnitude * 1e-6 ? 0 : Math.Atan2(right, forward);
        return new BeamDirection(
            Math.Round(azimuth * 180 / Math.PI, 1),
            Math.Round(Math.Atan2(up, horizontal) * 180 / Math.PI, 1));
    }
}

internal readonly struct RadarSweep
{
    private RadarSweep(BeamDirection direction, double range, double width)
    {
        Direction = direction;
        RangeMeters = range;
        WidthDegrees = width;
    }

    public bool Active => RangeMeters > 0;
    public BeamDirection Direction { get; }
    public double RangeMeters { get; }
    public double WidthDegrees { get; }

    public static RadarSweep Create(BeamDirection? direction, double rangeMeters, double widthDegrees)
    {
        if (!direction.HasValue || !(rangeMeters >= 1 && rangeMeters <= 1000000) ||
            !(widthDegrees >= 0.1 && widthDegrees <= 360))
        {
            return default;
        }

        return new RadarSweep(direction.Value, Math.Round(rangeMeters), Math.Round(widthDegrees, 1));
    }
}

internal enum JammerMode { Unknown, Noise, Drfm, Sas }

/// <summary>One observed transmission. Its aim does not imply a hit or a radar lock.</summary>
internal readonly struct JammerBeam
{
    public JammerBeam(JammerMode mode, int bandMask, double power, BeamDirection? direction,
        double directionalPower, ulong targetId = 0)
    {
        Mode = mode;
        BandMask = (bandMask & ~14) == 0 ? bandMask : 0;
        PowerPercent = power >= 0 && power <= 1 ? (int)Math.Round(power * 100) : -1;
        Direction = direction;
        // The game uses cos(angle)^n for the directional term. Its half-gain
        // contour is a display convention, not a hard edge or a burn-through range.
        WidthDegrees = directionalPower > 0 && !double.IsInfinity(directionalPower)
            ? Math.Round(2 * Math.Acos(Math.Pow(0.5, 1 / directionalPower)) * 180 / Math.PI, 1)
            : 0;
        TargetId = targetId;
    }

    private JammerBeam(in JammerBeam beam)
    {
        Mode = beam.Mode;
        BandMask = beam.BandMask;
        PowerPercent = beam.PowerPercent;
        Direction = beam.Direction;
        WidthDegrees = beam.WidthDegrees;
        TargetId = 0;
    }

    public JammerMode Mode { get; }
    public int BandMask { get; }
    public int PowerPercent { get; }
    public BeamDirection? Direction { get; }
    public double WidthDegrees { get; }
    public ulong TargetId { get; }
    public JammerBeam WithoutTarget() => new JammerBeam(in this);
}

// Each sample is a complete snapshot for one platform. Only active jammers
// need an array, and the producer never mutates a published array.
internal readonly struct SensorState
{
    public const int MaxTransmitters = 8;

    public SensorState(RadarSweep radar, ulong lockId, bool receivingJamming,
        JammerBeam[] transmitters = null, bool ownship = false)
    {
        Radar = radar;
        LockId = lockId;
        ReceivingJamming = receivingJamming;
        Transmitters = transmitters;
        Ownship = ownship;
    }

    public RadarSweep Radar { get; }
    public ulong LockId { get; }
    public bool ReceivingJamming { get; }
    public JammerBeam[] Transmitters { get; }
    public bool Ownship { get; }
    public int Count => Math.Min(Transmitters?.Length ?? 0, MaxTransmitters);
    public bool Active => Radar.Active || LockId != 0 || ReceivingJamming || Count > 0;
}
