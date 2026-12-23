using System;
using System.Collections.Generic;
using System.IO;
using VTOLVRTacviewSPRecorder.Core;

namespace VTOLVRTacviewSPRecorder.Tools.SyntheticAcmi;

/// <summary>Fictional 40 s test pattern over open water. No captured game data.</summary>
internal static class SyntheticSensors
{
    private const ulong Player = 0x100, Contact = 0x2A1, Ship = 0x3B2;

    public static string Generate()
    {
        VtolAircraftShapeCatalog.TryGetShape("EF-24G", out string shape);
        var plane = new EntityMetadata("Air+FixedWing", "EF-24G", "Blue", "Blue",
            callSign: "Specter", pilot: "Synthetic pilot", shape: shape);
        var other = new EntityMetadata("Air+FixedWing", "F/A-26B", "Red", "Red", callSign: "Contact");
        var ship = new EntityMetadata("Sea+Watercraft", "Test ship", "Red", "Red");
        var events = new List<TacviewEvent>();
        var poses = new List<TacviewEntityUpdate>();
        var sensors = new Dictionary<ulong, SensorState>();
        using var output = new StringWriter();
        using var writer = new TacviewEntityWriter(output, "VTOL VR Radar and EW - synthetic",
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero), leaveOpen: true);

        for (int tick = 0; tick <= 200; tick++)
        {
            double t = tick / 5.0;
            double bank = t >= 8 && t <= 16 ? 25 * Math.Sin((t - 8) * Math.PI / 8) : 0;
            EntityTransform player = Pose(0, 190 * t, 3000, 0, bank);
            EntityTransform contact = Pose(3400, 11500 - 150 * t, 4200, 180);
            EntityTransform surface = Pose(-4500, 9500, 12, 0);
            poses.Clear();
            poses.Add(TacviewEntityUpdate.Upsert(Player, player, plane));
            if (t < 32)
                poses.Add(TacviewEntityUpdate.Upsert(Contact, contact, other));
            else if (t == 32)
                poses.Add(TacviewEntityUpdate.Delete(Contact, TacviewEntityRemovalReason.LeftArea, "Contact"));
            if (tick == 0) poses.Add(TacviewEntityUpdate.Upsert(Ship, surface, ship));

            sensors.Clear();
            bool searching = t >= 1 && t < 8 || t >= 14 && t < 30;
            bool tracking = t >= 8 && t < 14 || t >= 30 && t < 32;
            JammerBeam[] beams = null;
            if (t >= 5 && t < 17)
            {
                var noise = new JammerBeam(JammerMode.Noise, 2, 0.6, Aim(player, surface), 9, Ship);
                var drfm = new JammerBeam(JammerMode.Drfm, 8, 0.4, Aim(player, contact), 26, Contact);
                beams = t >= 9 && t < 16 ? new[] { noise, drfm } : new[] { noise };
            }
            sensors[Player] = new SensorState(searching ? Sweep(t, 16000) : default,
                tracking ? Contact : 0, t >= 21 && t < 27, beams, ownship: true);
            if (t >= 3 && t < 28)
            {
                var sas = new JammerBeam(JammerMode.Sas, 4, 1, Aim(surface, player), 14, Player);
                sensors[Ship] = new SensorState(Sweep(t + 2, 12500), 0, t >= 6 && t < 18,
                    t >= 20 ? new[] { sas } : null);
            }
            if (t >= 18 && t < 25)
            {
                sensors[Contact] = new SensorState(default, Player, false);
            }
            writer.WriteFrame(t, poses, events, default, sensors);
        }
        return output.ToString();
    }

    private static EntityTransform Pose(double east, double north, double altitude, double yaw, double bank = 0) =>
        new EntityTransform(-145 + east / 111320, north / 110574, altitude, bank, 0, yaw, east, north, yaw);

    private static RadarSweep Sweep(double time, double range)
    {
        double az = 0.8 * Math.Sin(time * 1.65);
        return RadarSweep.Create(BeamDirection.FromLocal(Math.Sin(az), 0.09, Math.Cos(az)), range, 16);
    }

    // Both emitting platforms face north. Undo the player's bank just as
    // InverseTransformDirection does for the corresponding live pose.
    private static BeamDirection? Aim(EntityTransform from, EntityTransform to)
    {
        double x = to.NativeUPositionMeters - from.NativeUPositionMeters;
        double y = to.AltitudeMeters - from.AltitudeMeters;
        double bank = from.RollDegrees * Math.PI / 180;
        return BeamDirection.FromLocal(x * Math.Cos(bank) - y * Math.Sin(bank),
            x * Math.Sin(bank) + y * Math.Cos(bank), to.NativeVPositionMeters - from.NativeVPositionMeters);
    }
}
