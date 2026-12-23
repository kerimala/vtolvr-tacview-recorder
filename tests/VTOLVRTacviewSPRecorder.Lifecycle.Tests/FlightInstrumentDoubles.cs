// Only the read-only surface used by VtolOwnshipTelemetry.
public sealed partial class Actor
{
    public bool alive = true;
    public bool isActiveAndEnabled = true;
    public bool ThrowOnFlightInfo;
    public FlightInfo Instruments = new FlightInfo();
    public FlightInfo flightInfo => ThrowOnFlightInfo
        ? throw new InvalidOperationException("instrument offline")
        : Instruments;
}

public sealed class FlightInfo
{
    public bool isActiveAndEnabled = true;
    public object rb = new object();
    public float indicatedAirspeed, airspeed, aoa, playerGs;
    public bool isLanded, gCalculationsPaused;
    public bool updatePlayerG = true;
    public WheelsController wheelsController = new WheelsController();
    public RaySpringDamper[] suspensions;
}

public sealed class RaySpringDamper
{
    public bool isActiveAndEnabled = true;
}

public sealed class WheelsController
{
    public bool isActiveAndEnabled = true;
    public GearAnimator gearAnimator = new GearAnimator();
}

public sealed class GearAnimator
{
    public enum GearStates { Extended, Retracted, Moving }
    public GearStates state;
}

public sealed class VehicleMaster
{
    public Actor actor;
    public FuelTank[] fuelTanks;
    public Tailhook tailhook;
}

public sealed class Tailhook
{
    public bool isDeployed;
}

public sealed class FuelTank
{
    public bool isActiveAndEnabled = true;
    public float maxFuel, fuel, totalFuel, fuelDensity;
}
