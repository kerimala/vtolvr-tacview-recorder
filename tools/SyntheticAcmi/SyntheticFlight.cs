using System;
using System.Collections.Generic;
using System.IO;
using VTOLVRTacviewSPRecorder.Core;

namespace VTOLVRTacviewSPRecorder.Tools.SyntheticAcmi;

/// <summary>A deterministic, fictional circuit for inspecting the real ACMI writer.</summary>
internal static class SyntheticFlight
{
    private const double Degrees = 180 / Math.PI;
    private const double Takeoff = 15;
    private const double Touchdown = Takeoff + 120;
    private const double Stop = Touchdown + 20;

    public static string Generate()
    {
        const ulong id = EntityRegistry.InitialOwnshipObjectId;
        VtolAircraftShapeCatalog.TryGetShape("F/A-26B", out string shape);
        var plane = new EntityMetadata("Air+FixedWing", "F/A-26B", "Allies", "Blue",
            callSign: "Demo 1", pilot: "Synthetic pilot", shape: shape);
        var updates = new List<TacviewEntityUpdate>(1);
        var events = new List<TacviewEvent>();
        using var output = new StringWriter();
        using var writer = new TacviewEntityWriter(output, "Synthetic training circuit",
            new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero), leaveOpen: true);

        // Two identical legs in opposite directions return to the same runway.
        // Each leg has ten straight seconds on either side of a smooth turn.
        double east = 0, north = 0, lastEast = 0, lastNorth = 0;
        for (int tick = 0; tick <= Stop * 10; tick++)
        {
            double time = tick / 10.0;
            double airborne = Math.Clamp(time - Takeoff, 0, Touchdown - Takeoff);
            bool ground = time < Takeoff || time >= Touchdown;
            double turn = Math.Clamp((airborne % 60 - 10) / 40, 0, 1);
            double yaw = Math.PI * (Math.Floor(airborne / 60) + turn) - 0.5 * Math.Sin(2 * Math.PI * turn);
            double turnRate = Math.PI / 20 * SquaredSine(Math.PI * turn);
            double speed = time < Takeoff ? 72 * time / Takeoff :
                time >= Touchdown ? 72 * (Stop - time) / (Stop - Touchdown) :
                72 + 28 * SquaredSine(Math.PI * airborne / 60);
            double eastSpeed = speed * Math.Sin(yaw);
            double northSpeed = speed * Math.Cos(yaw);
            east += (eastSpeed + lastEast) / 20;
            north += (northSpeed + lastNorth) / 20;
            lastEast = eastSpeed;
            lastNorth = northSpeed;

            double height = 380 * SquaredSine(Math.PI * airborne / 120);
            double climb = 380 * Math.PI / 120 * Math.Sin(Math.PI * airborne / 60);
            double bank = Math.Atan(speed * turnRate / 9.81);
            double g = 1 / Math.Cos(bank);
            double tas = Math.Sqrt(speed * speed + climb * climb);
            double ias = tas * Math.Exp(-height / 20000);
            double rotation = Math.Clamp(Math.Min(time - Takeoff + 3, Touchdown + 3 - time) / 3, 0, 1);
            double aoa = rotation * (7.5 - 2 * SquaredSine(Math.PI * airborne / 60) + 1.5 * (g - 1));
            double pitch = aoa + (ground ? 0 : Degrees * Math.Atan2(climb, speed));
            double fuel = 3500 - time * 1.6;
            bool? gear = time < 18 || time >= 121 ? true : time >= 21 && time < 118 ? false : null;
            var sample = new OwnshipTelemetry(id, ias, tas, tas > 0 ? aoa : null, g,
                fuel, fuel * 0.84, ground, gear, hookDown: false);
            double heading = yaw * Degrees % 360;
            var pose = new EntityTransform(-145 + east / 111320, north / 110574, 2 + height,
                bank * Degrees, pitch, heading, east, north, heading);
            updates.Clear();
            updates.Add(TacviewEntityUpdate.Upsert(id, pose, plane));
            writer.WriteFrame(time, updates, events, in sample);
        }
        return output.ToString();
    }

    private static double SquaredSine(double radians)
    {
        double value = Math.Sin(radians);
        return value * value;
    }
}
