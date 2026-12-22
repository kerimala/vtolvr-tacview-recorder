using System;
using VTOLVRTacviewSPRecorder.Core;

namespace VTOLVRTacviewSPRecorder.Main;

/// <summary>Reads the same live instruments as the cockpit, on Unity's thread.</summary>
internal sealed class VtolOwnshipTelemetry
{
    private double _nextWarning;

    public OwnshipTelemetry Sample(Actor actor, ulong objectId, double now)
    {
        FlightSceneManager manager;
        try
        {
            manager = FlightSceneManager.instance;
            if (manager == null || actor == null || manager.playerActor != actor ||
                manager.playerHasEjected || !actor.alive || !actor.isActiveAndEnabled)
            {
                // A pose was sampled but no instruments are available. Break
                // contact continuity even if the player returns on the next tick.
                return new OwnshipTelemetry(objectId);
            }
        }
        catch (Exception ex)
        {
            Warn(now, ex);
            return new OwnshipTelemetry(objectId);
        }

        double? ias = null, tas = null, aoa = null, verticalG = null;
        bool? onGround = null, gearDown = null, hookDown = null;
        double? liters = null, kilograms = null;
        try
        {
            FlightInfo info = actor.flightInfo;
            if (info != null && info.isActiveAndEnabled && info.rb != null)
            {
                ias = info.indicatedAirspeed;
                tas = info.airspeed;
                if (tas > 0 && !double.IsInfinity(tas.Value))
                {
                    aoa = info.aoa;
                }
                if (info.updatePlayerG && !info.gCalculationsPaused)
                {
                    verticalG = info.playerGs;
                }

                // Without wheels or suspension data, isLanded can be a
                // default false on third-party aircraft.
                WheelsController wheels = info.wheelsController;
                if (wheels != null && wheels.isActiveAndEnabled)
                {
                    onGround = info.isLanded;
                    GearAnimator gear = wheels.gearAnimator;
                    if (gear != null)
                    {
                        switch (gear.state)
                        {
                            case GearAnimator.GearStates.Extended: gearDown = true; break;
                            case GearAnimator.GearStates.Retracted: gearDown = false; break;
                        }
                    }
                }
                else if (wheels == null && info.suspensions != null)
                {
                    foreach (RaySpringDamper suspension in info.suspensions)
                    {
                        if (suspension != null && suspension.isActiveAndEnabled)
                        {
                            onGround = info.isLanded;
                            break;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Warn(now, ex);
        }

        try
        {
            VehicleMaster vehicle = manager.playerVehicleMaster;
            if (vehicle != null && vehicle.actor == actor)
            {
                if (vehicle.tailhook != null)
                {
                    hookDown = vehicle.tailhook.isDeployed;
                }

                // Each stock vehicle has one root tank. Its totalFuel already
                // includes attached tanks. Never sum an ambiguous tank list.
                FuelTank[] tanks = vehicle.fuelTanks;
                FuelTank tank = tanks != null && tanks.Length == 1 ? tanks[0] : null;
                if (tank != null && tank.isActiveAndEnabled && tank.maxFuel > 0 &&
                    !float.IsInfinity(tank.maxFuel))
                {
                    float total = tank.totalFuel;
                    float internalFuel = tank.fuel;
                    // Awake can initialize internal fuel before the total.
                    if (internalFuel >= 0 && total >= internalFuel && !float.IsInfinity(total))
                    {
                        liters = total;
                        if (tank.fuelDensity > 0)
                        {
                            // VTOL VR stores metric tonnes per liter.
                            kilograms = total * (double)tank.fuelDensity * 1000.0;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Warn(now, ex);
        }

        return new OwnshipTelemetry(objectId, ias, tas, aoa, verticalG,
            liters, kilograms, onGround, gearDown, hookDown);
    }

    private void Warn(double now, Exception error)
    {
        if (now >= _nextWarning)
        {
            _nextWarning = now + 10;
            LogWarn($"Optional ownship instruments unavailable: {error.GetType().Name}: {error.Message}");
        }
    }
}
