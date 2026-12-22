using VTOLVRTacviewSPRecorder.Core;
using VTOLVRTacviewSPRecorder.Main;
using Xunit;

namespace VTOLVRTacviewSPRecorder.Lifecycle.Tests;

[Collection("Native VTOL state")]
public sealed class OwnshipInstrumentTests : IDisposable
{
    private readonly VtolOwnshipTelemetry _source = new();
    private readonly Actor _player = new();
    private readonly FuelTank _tank = new()
    {
        maxFuel = 7100, totalFuel = 7100, fuel = 7100, fuelDensity = 0.00084f
    };
    private readonly VehicleMaster _vehicle;
    private FlightInfo Info => _player.Instruments;

    public OwnshipInstrumentTests()
    {
        Logger.Messages.Clear();
        _vehicle = new VehicleMaster { actor = _player, fuelTanks = new[] { _tank } };
        FlightSceneManager.instance = new FlightSceneManager
        {
            playerActor = _player, playerVehicleMaster = _vehicle
        };
        Info.indicatedAirspeed = 82;
        Info.airspeed = 90;
        Info.aoa = 8.5f;
        Info.playerGs = -1.2f;
    }

    public void Dispose() => FlightSceneManager.instance = null;
    private OwnshipTelemetry Read(double now = 0) => _source.Sample(_player, 0x10f, now);

    [Fact]
    public void ReadsCurrentPlayerInNativeUnitsAfterRespawn()
    {
        _vehicle.tailhook = new Tailhook { isDeployed = true };
        Info.isLanded = true;
        var sample = Read();
        Assert.Equal(0x10ful, sample.ObjectId);
        Assert.Equal(82, sample.IndicatedAirspeed);
        Assert.Equal(90, sample.TrueAirspeed);
        Assert.Equal(8.5, sample.AngleOfAttack);
        Assert.Equal(-1.2, sample.VerticalG);
        Assert.True(sample.OnGround);
        Assert.True(sample.GearDown);
        Assert.True(sample.HookDown);
        Assert.Equal(7100, sample.FuelLiters);
        Assert.Equal(5964, sample.FuelKilograms);
    }

    [Theory]
    [InlineData("other player")]
    [InlineData("ejected")]
    [InlineData("inactive")]
    [InlineData("dead")]
    [InlineData("manager gone")]
    public void DoesNotReadTheWrongVehicle(string reason)
    {
        switch (reason)
        {
            case "other player": FlightSceneManager.instance.playerActor = new Actor(); break;
            case "ejected": FlightSceneManager.instance.playerHasEjected = true; break;
            case "inactive": _player.isActiveAndEnabled = false; break;
            case "dead": _player.alive = false; break;
            case "manager gone": FlightSceneManager.instance = null; break;
        }
        Assert.Equal(new OwnshipTelemetry(0x10f), Read());
    }

    [Fact]
    public void IncludesExternalFuelOnceAndUsesEachTanksDensity()
    {
        _tank.totalFuel = 8200;
        _tank.fuelDensity = 0.0008f;
        Assert.Equal(8200, Read().FuelLiters);
        Assert.Equal(6560, Read().FuelKilograms);
        _tank.totalFuel = _tank.fuel = 0;
        Assert.Equal(0, Read().FuelKilograms);
    }

    [Theory]
    [InlineData("uninitialized total")]
    [InlineData("multiple roots")]
    [InlineData("stale vehicle")]
    [InlineData("missing tank")]
    [InlineData("disabled")]
    [InlineData("invalid")]
    [InlineData("negative internal")]
    [InlineData("invalid capacity")]
    public void AmbiguousOrUnavailableFuelDoesNotHideAirData(string reason)
    {
        switch (reason)
        {
            case "uninitialized total": _tank.totalFuel = 0; break;
            case "multiple roots": _vehicle.fuelTanks = new[] { _tank, _tank }; break;
            case "stale vehicle": _vehicle.actor = new Actor(); break;
            case "missing tank": _vehicle.fuelTanks = null; break;
            case "disabled": _tank.isActiveAndEnabled = false; break;
            case "invalid": _tank.totalFuel = float.NaN; break;
            case "negative internal": _tank.fuel = -1; break;
            case "invalid capacity": _tank.maxFuel = float.PositiveInfinity; break;
        }
        var sample = Read();
        Assert.Null(sample.FuelLiters);
        Assert.Null(sample.FuelKilograms);
        Assert.Equal(82, sample.IndicatedAirspeed);
    }

    [Fact]
    public void UnknownDensityAndMissingHookStayUnavailable()
    {
        _tank.fuelDensity = float.NaN;
        Assert.Equal(7100, Read().FuelLiters);
        Assert.Null(Read().FuelKilograms);
        Assert.Null(Read().HookDown);
    }

    [Fact]
    public void AircraftWithPilotGUpdatesDisabledDoesNotReportStaleLoad()
    {
        Info.updatePlayerG = false;
        var sample = Read();
        Assert.Null(sample.VerticalG);
        Assert.Equal(82, sample.IndicatedAirspeed);
        Info.updatePlayerG = true;
        Info.playerGs = 0;
        Assert.Equal(0, Read().VerticalG);
    }

    [Fact]
    public void ParkedPausedAndTransitioningInstrumentsDoNotInventReadings()
    {
        Info.indicatedAirspeed = Info.airspeed = 0;
        Info.gCalculationsPaused = true;
        Info.wheelsController.gearAnimator.state = GearAnimator.GearStates.Moving;
        var sample = Read();
        Assert.Equal(0, sample.IndicatedAirspeed);
        Assert.Null(sample.AngleOfAttack);
        Assert.Null(sample.VerticalG);
        Assert.Null(sample.GearDown);
        Info.wheelsController.gearAnimator.state = GearAnimator.GearStates.Retracted;
        Assert.False(Read().GearDown);
        Info.wheelsController = null;
        Assert.Null(Read().OnGround);
        Info.suspensions = new[] { new RaySpringDamper() };
        Assert.False(Read().OnGround);
        Info.suspensions[0].isActiveAndEnabled = false;
        Assert.Null(Read().OnGround);
    }

    [Fact]
    public void MissingOrFaultingInstrumentsLeaveFuelAvailableAndWarningsBounded()
    {
        Info.rb = null;
        Assert.Null(Read().TrueAirspeed);
        _player.Instruments = null;
        Assert.Equal(5964, Read().FuelKilograms);
        _player.ThrowOnFlightInfo = true;
        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(7100, Read(i / 10.0).FuelLiters);
        }
        Assert.Single(Logger.Messages);
        _player.ThrowOnFlightInfo = false;
        _player.Instruments = new FlightInfo { indicatedAirspeed = 135 };
        Assert.Equal(135, Read(10).IndicatedAirspeed);
    }
}
