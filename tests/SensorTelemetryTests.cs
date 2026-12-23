using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using VTOLVRTacviewSPRecorder.Core;
using Xunit;

namespace VTOLVRTacviewSPRecorder.Core.Tests;

public sealed class SensorTelemetryTests : IDisposable
{
    private readonly Capture _output = new Capture();
    private readonly TacviewEntityWriter _writer;
    private readonly List<TacviewEvent> _events = new List<TacviewEvent>();
    private readonly Dictionary<ulong, SensorState> _active = new Dictionary<ulong, SensorState>();
    private static readonly EntityMetadata Platform = new EntityMetadata("Air+FixedWing", "Test", "Blue", "Blue");
    private static readonly RadarSweep Sweep = RadarSweep.Create(BeamDirection.FromLocal(1, 1, 1), 20000, 12.5);

    public SensorTelemetryTests()
    {
        _writer = new TacviewEntityWriter(_output, "Sensors", DateTimeOffset.UnixEpoch, leaveOpen: true);
    }

    public void Dispose() => _writer.Dispose();

    private static TacviewEntityUpdate Pose(ulong id) => TacviewEntityUpdate.Upsert(id, default, Platform);
    private static TacviewEntityUpdate Drop(ulong id) =>
        TacviewEntityUpdate.Delete(id, TacviewEntityRemovalReason.Deleted, "Test");

    private string Frame(double time, params TacviewEntityUpdate[] items)
    {
        _output.GetStringBuilder().Clear();
        _writer.WriteFrame(time, items.ToList(), _events, default, _active);
        return _output.ToString();
    }

    [Theory]
    [InlineData(0, 0, 1, 0, 0)]
    [InlineData(1, 0, 0, 90, 0)]
    [InlineData(-1, 0, 1, -45, 0)]
    [InlineData(0, 1, -1, 180, 45)]
    [InlineData(0, -2, 0, 0, -90)]
    [InlineData(0, 1, 0, 0, 90)]
    public void LocalAxesMatchAcmi(double x, double y, double z, double az, double el)
    {
        BeamDirection d = BeamDirection.FromLocal(x, y, z).Value;
        Assert.Equal(az, d.Azimuth);
        Assert.Equal(el, d.Elevation);
    }

    [Fact]
    public void InvalidGeometryIsNeverInvented()
    {
        Assert.Null(BeamDirection.FromLocal(0, 0, 0));
        Assert.Null(BeamDirection.FromLocal(double.NaN, 0, 1));
        Assert.Null(BeamDirection.FromLocal(0, double.PositiveInfinity, 1));
        Assert.False(RadarSweep.Create(null, 12000, 30).Active);
        Assert.False(RadarSweep.Create(Sweep.Direction, 0, 30).Active);
        Assert.False(RadarSweep.Create(Sweep.Direction, double.PositiveInfinity, 30).Active);
        Assert.False(RadarSweep.Create(Sweep.Direction, 12000, double.NaN).Active);
        Assert.False(RadarSweep.Create(Sweep.Direction, 12000, 361).Active);
        _active[0x100] = new SensorState(default, 0, false, new[]
        {
            new JammerBeam(JammerMode.Unknown, 1, double.NaN, null, double.NaN)
        });
        string text = Frame(0, Pose(0x100));
        Assert.Contains("VTOLEW=1:0;TX:0:-1:?:?:0:0", text);
        Assert.DoesNotContain("RadarMode", text);
        Assert.DoesNotContain("LockedTarget", text);
    }

    [Fact]
    public void StaticEmittersWriteDeltasWithoutMovementOrRepeatedMessages()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            _active[0x100] = new SensorState(Sweep, 0x2af, true, ownship: true);
            string start = Frame(0, Pose(0x100), Pose(0x2af));
            Assert.Contains("RadarMode=1,RadarAzimuth=45,RadarElevation=35.3,RadarRange=20000", start);
            Assert.Contains("RadarHorizontalBeamwidth=12.5,RadarVerticalBeamwidth=12.5", start);
            Assert.Contains("LockedTargetMode=1,LockedTarget=2AF,VTOLEW=1:1", start);
            Assert.Contains("Event=Message|100|2AF|Radar lock\n", start);
            Assert.Contains("Event=Message|100|Radar reports jamming\n", start);
            Assert.Empty(Frame(0.2));
            var turned = RadarSweep.Create(BeamDirection.FromLocal(-1, 1, 1), 20000, 12.5);
            _active[0x100] = new SensorState(turned, 0x2af, true, ownship: true);
            Assert.Equal("#0.400\n100,RadarAzimuth=-45\n", Frame(0.4));
            _active.Clear();
            string end = Frame(0.6);
            Assert.Contains("100,RadarMode=0,LockedTargetMode=0,LockedTarget=,VTOLEW=1:0\n", end);
            Assert.Contains("Radar lock cleared", end);
            Assert.Contains("jamming indication cleared", end);
            Assert.Empty(Frame(0.8));
            _active[0x100] = new SensorState(turned, 0, false);
            Assert.Contains("RadarMode=1,RadarAzimuth=-45,RadarElevation=35.3,RadarRange=20000", Frame(1));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Fact]
    public void TwoSimultaneousJammersAreIndependentOfRadarAndLock()
    {
        var noise = new JammerBeam(JammerMode.Noise, 2, 0.6, BeamDirection.FromLocal(-1, 0, 1), 1, 0x2aa);
        var drfm = new JammerBeam(JammerMode.Drfm, 8, 0.4, BeamDirection.FromLocal(0, 0, 1), 2, 0x2ab);
        _active[0x100] = new SensorState(Sweep, 0x2ab, false, new[] { noise, drfm });
        string start = Frame(0, Pose(0x100), Pose(0x2aa), Pose(0x2ab));
        Assert.Contains("LockedTarget=2AB,VTOLEW=1:0;NOISE:2:60:-45:0:120:2AA;DRFM:8:40:0:0:90:2AB", start);
        Assert.Contains("EW NOISE Low + DRFM High", start);
        Assert.Empty(Frame(1));
        var moved = new JammerBeam(JammerMode.Noise, 2, 0.7, BeamDirection.FromLocal(0, 1, 1), 1, 0x2aa);
        _active[0x100] = new SensorState(Sweep, 0x2ab, false, new[] { moved, drfm });
        string update = Frame(2);
        Assert.Contains(";NOISE:2:70:0:45:120:2AA;DRFM", update);
        Assert.DoesNotContain("Event=", update);
        Assert.DoesNotContain("Radar", update);
        _active[0x100] = new SensorState(Sweep, 0x2ab, false, new[] { drfm });
        Assert.Contains("EW DRFM High\n", Frame(3));
        _active[0x100] = new SensorState(Sweep, 0x2ab, false);
        string stop = Frame(4);
        Assert.Contains("100,VTOLEW=1:0\n", stop);
        Assert.Contains("EW transmission ended", stop);
        Assert.DoesNotContain("LockedTarget", stop);
    }

    [Fact]
    public void ContactsMustBeLiveAndCannotBeSelfOrDeleted()
    {
        _active[0x100] = new SensorState(default, 0x101, false);
        _active[0x102] = new SensorState(default, 0x102, false);
        _active[0x200] = new SensorState(Sweep, 0x100, false);
        string text = Frame(0, Pose(0x100), Pose(0x102));
        Assert.DoesNotContain("LockedTarget", text);
        Assert.DoesNotContain("RadarMode", text);
        Assert.Contains("LockedTarget=101", Frame(1, Pose(0x101)));
        _active[0x100] = new SensorState(default, 0x102, false);
        Assert.Contains("LockedTarget=102", Frame(2));
        Assert.Contains("LockedTargetMode=0,LockedTarget=\n", Frame(3, Drop(0x102)));
        Assert.Empty(Frame(4));
        Assert.Equal("#5.000\n-100\n", Frame(5, Drop(0x100)));
        Assert.Empty(Frame(6));
    }

    [Fact]
    public void DeletingATargetBetweenSamplesClearsOnlyItsBindingsBeforeDeletion()
    {
        var beam = new JammerBeam(JammerMode.Sas, 6, 1, Sweep.Direction, 2, 0x111);
        _active[0x100] = new SensorState(Sweep, 0x111, false, new[] { beam });
        Frame(0, Pose(0x100), Pose(0x111));
        _output.GetStringBuilder().Clear();
        _writer.WriteFrame(0.1, new List<TacviewEntityUpdate> { Pose(0x100) }, _events);
        Assert.Empty(_output.ToString());
        _writer.WriteFrame(0.15, new List<TacviewEntityUpdate> { Drop(0x111) }, _events);
        string text = _output.ToString();
        Assert.Contains("LockedTargetMode=0,LockedTarget=,VTOLEW=1:0;SAS:6:100:45:35.3:90:0\n-111\n", text);
        Assert.DoesNotContain("RadarMode", text);
        Assert.Equal(0x111UL, _active[0x100].Transmitters[0].TargetId);
        Assert.Empty(Frame(0.2));
    }

    [Fact]
    public void FailureBeforeCommitDoesNotLoseTransitions()
    {
        _active[0x100] = new SensorState(Sweep, 0x200, true, ownship: true);
        _output.Fail = true;
        Assert.Throws<IOException>(() => Frame(0, Pose(0x100), Pose(0x200)));
        _output.Fail = false;
        Assert.Contains("RadarMode=1", Frame(0, Pose(0x100), Pose(0x200)));
        _active.Clear();
        _output.Fail = true;
        Assert.Throws<IOException>(() => Frame(1));
        _output.Fail = false;
        string retry = Frame(1);
        Assert.Contains("RadarMode=0", retry);
        Assert.Contains("Radar lock cleared", retry);
        Assert.Empty(Frame(2));
    }

    private sealed class Capture : StringWriter
    {
        public bool Fail;
        public override void Flush()
        {
            if (Fail) throw new IOException("Synthetic flush failure");
            base.Flush();
        }
    }
}
