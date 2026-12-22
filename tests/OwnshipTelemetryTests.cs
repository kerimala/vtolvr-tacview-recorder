using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using VTOLVRTacviewSPRecorder.Core;
using Xunit;

namespace VTOLVRTacviewSPRecorder.Core.Tests;

public sealed class OwnshipTelemetryTests : IDisposable
{
    private readonly FailingWriter _text = new FailingWriter();
    private readonly TacviewEntityWriter _writer;
    private readonly List<TacviewEvent> _events = new List<TacviewEvent>();
    private readonly List<TacviewEntityUpdate> _poses = new List<TacviewEntityUpdate> { Pose(0x100) };

    public OwnshipTelemetryTests()
    {
        _writer = new TacviewEntityWriter(_text, "Telemetry", DateTimeOffset.UnixEpoch, leaveOpen: true);
    }

    public void Dispose() => _writer.Dispose();

    [Fact]
    public void PlayerReadingsUseInvariantAcmiUnitsAndNeverLeakToOtherObjects()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            _poses.Add(Pose(0x101));
            Write(0, new OwnshipTelemetry(0x100, 74.26, 83.44, -3.25, -1.237,
                7100, 5964, onGround: false, gearDown: true, hookDown: false));
            string[] lines = _text.ToString().Split('\n');
            Assert.EndsWith(",IAS=74.3,TAS=83.4,AOA=-3.3,VerticalGForce=-1.24,FuelVolume=7100," +
                "FuelWeight=5964,OnGround=0,LandingGear=1,Tailhook=0",
                Assert.Single(lines, line => line.StartsWith("100,")));
            Assert.DoesNotContain("IAS=", Assert.Single(lines, line => line.StartsWith("101,")));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void StationaryAircraftWritesOnlyChangedReadingsIncludingZeroAndRefuel()
    {
        Write(0, new OwnshipTelemetry(0x100, 0, 0, verticalG: 1, fuelLiters: 500.1, onGround: true));
        int start = _text.GetStringBuilder().Length;
        Write(0.1, new OwnshipTelemetry(0x100, 0.02, 0, verticalG: 1.001, fuelLiters: 500.3, onGround: true));
        Write(0.2, new OwnshipTelemetry(0x100, 0, 0, verticalG: 1, fuelLiters: 650, onGround: true));
        Write(0.3, new OwnshipTelemetry(0x100, 0, 0, verticalG: 1, fuelLiters: 0, onGround: false));
        Assert.Equal("#0.200\n100,FuelVolume=650\n#0.300\n100,FuelVolume=0,OnGround=0\n",
            _text.ToString().Substring(start));
    }

    [Fact]
    public void InvalidSensorsAreOmittedIndependentlyAndReappearWithTheirNextValue()
    {
        Write(0, new OwnshipTelemetry(0x100, 80, 90, 4, 1, 200, 168));
        int start = _text.GetStringBuilder().Length;
        Write(0.1, new OwnshipTelemetry(0x100, double.NaN, -3, 181, double.NegativeInfinity,
            double.PositiveInfinity, -1, gearDown: false));
        Write(0.2, new OwnshipTelemetry(0x100, 80, 90, 4, 1, 200, 168, gearDown: false));
        Assert.Equal("#0.100\n100,LandingGear=0\n#0.200\n100,IAS=80,TAS=90,AOA=4," +
            "VerticalGForce=1,FuelVolume=200,FuelWeight=168\n", _text.ToString().Substring(start));
    }

    [Fact]
    public void NoSampleCreatesAnObjectOrAttachesToADeletion()
    {
        Write(0, new OwnshipTelemetry(0x102, 80));
        _poses[0] = TacviewEntityUpdate.Delete(0x100, TacviewEntityRemovalReason.Deleted, "Player");
        Write(0.1, new OwnshipTelemetry(0x100, 92));
        Assert.DoesNotContain("IAS=", _text.ToString());
        Assert.Contains("-100\n", _text.ToString());
        _poses[0] = Pose(0x102);
        Write(0.2, new OwnshipTelemetry(0x102, 80));
        Assert.Contains(",IAS=80\n", _text.ToString());
    }

    [Fact]
    public void TakeoffAndLandingUseFirstContactReadingsAndOnlyFireOnce()
    {
        Stable(0, true);
        Write(1.25, new OwnshipTelemetry(0x100, 72, angleOfAttack: 7.3, fuelKilograms: 2520, onGround: false));
        Stable(1.5, false);
        Write(2.75, new OwnshipTelemetry(0x100, 65, angleOfAttack: 8.6, onGround: true));
        Stable(3, true);
        var lines = _text.ToString().Split('\n').Where(s => s.StartsWith("0,Event="));
        Assert.Equal(new[]
        {
            "0,Event=TakenOff|100|Takeoff / IAS 140 kt / AOA 7.3 deg / Fuel 2520 kg",
            "0,Event=Landed|100|Touchdown / IAS 126 kt / AOA 8.6 deg"
        }, lines);
        Assert.Contains("#2.000\n0,Event=TakenOff", _text.ToString());
        Assert.Contains("#3.250\n0,Event=Landed", _text.ToString());
    }

    [Theory]
    [InlineData(2.0)]
    [InlineData(1617.4)]
    public void ContactAtTenHertzConfirmsExactlyAtThreeTenthsOfASecond(double contact)
    {
        Stable(contact - 1.25, false);
        for (int i = 0; i <= 2; i++)
        {
            Write(contact + i / 10.0, new OwnshipTelemetry(0x100, onGround: true));
        }
        Assert.DoesNotContain("0,Event=", _text.ToString());
        Write(contact + 0.3, new OwnshipTelemetry(0x100, onGround: true));
        Assert.EndsWith("0,Event=Landed|100|Touchdown\n", _text.ToString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StartupAndBriefChangesInContactDoNotGenerateFlightEvents(bool onGround)
    {
        Write(0, new OwnshipTelemetry(0x100, onGround: !onGround));
        Stable(0.25, onGround);
        Write(1.5, new OwnshipTelemetry(0x100, onGround: !onGround));
        Write(1.6, new OwnshipTelemetry(0x100, onGround: !onGround));
        Stable(1.75, onGround);
        Assert.DoesNotContain("0,Event=", _text.ToString());
        Assert.Contains(",OnGround=0", _text.ToString());
        Assert.Contains(",OnGround=1", _text.ToString());
    }

    [Theory]
    [InlineData("gap")]
    [InlineData("missing contact")]
    [InlineData("replacement")]
    public void ContactContinuityIsRequiredForAnEvent(string reason)
    {
        Stable(0, false);
        if (reason == "missing contact") Write(1.125, new OwnshipTelemetry(0x100, 40));
        if (reason == "replacement") _poses[0] = Pose(0x105);
        Stable(reason == "gap" ? 5 : 1.25, true);
        Assert.DoesNotContain("0,Event=", _text.ToString());
        Assert.Contains(",OnGround=1", _text.ToString());
    }

    [Fact]
    public void PlayerReplacementWithTheSameReadingsGetsAnIndependentFirstSample()
    {
        Write(0, new OwnshipTelemetry(0x100, 70, onGround: true));
        _poses[0] = Pose(0x10a);
        Write(0.1, new OwnshipTelemetry(0x10a, 70, onGround: true));
        Assert.Contains(",IAS=70,OnGround=1", Assert.Single(
            _text.ToString().Split('\n'), line => line.StartsWith("10A,")));
    }

    [Fact]
    public void FailedOutputDoesNotCommitAnEventOrAdvanceInstrumentDeltas()
    {
        Stable(0, false);
        Write(1.25, new OwnshipTelemetry(0x100, 50, onGround: true));
        var confirmed = new OwnshipTelemetry(0x100, 40, onGround: true);
        _text.FailNextWrite = true;
        Assert.Throws<IOException>(() => Write(1.625, confirmed));
        Write(1.625, confirmed);
        Assert.EndsWith("100,IAS=40\n0,Event=Landed|100|Touchdown / IAS 97 kt\n", _text.ToString());
    }

    private void Stable(double start, bool ground)
    {
        for (int i = 0; i <= 4; i++)
        {
            Write(start + i * 0.25, new OwnshipTelemetry(_poses[0].ObjectId, onGround: ground));
        }
    }

    private void Write(double time, OwnshipTelemetry sample) => _writer.WriteFrame(time, _poses, _events, in sample);

    private static TacviewEntityUpdate Pose(ulong id) =>
        TacviewEntityUpdate.Upsert(id, default, new EntityMetadata("Air", "Test", "Allies", "Blue"));

    private sealed class FailingWriter : StringWriter
    {
        public bool FailNextWrite;

        public override void Write(string value)
        {
            if (FailNextWrite)
            {
                FailNextWrite = false;
                throw new IOException("Synthetic failure");
            }
            base.Write(value);
        }
    }
}
