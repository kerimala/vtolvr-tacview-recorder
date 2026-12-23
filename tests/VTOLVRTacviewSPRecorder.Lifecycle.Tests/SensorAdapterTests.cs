using VTOLVRTacviewSPRecorder.Core;
using VTOLVRTacviewSPRecorder.Main;
using UnityEngine;
using Xunit;
using Tx = RadarJammer.JTransmitter;

namespace VTOLVRTacviewSPRecorder.Lifecycle.Tests;

[Collection("Native VTOL state")]
public sealed class SensorAdapterTests
{
    private readonly EntityRegistry _registry = new();
    private readonly Actor _aircraft = new(), _other = new();
    private readonly VtolSensorAdapter _adapter;
    private static readonly EntityMetadata Meta = new("Air+FixedWing", "Demo", "Blue", "Blue");

    public SensorAdapterTests()
    {
        Time.realtimeSinceStartupAsDouble = 0;
        Logger.Messages.Clear();
        _adapter = new VtolSensorAdapter(_registry);
        _registry.Register(_aircraft, EntityKind.Aircraft, true, Meta);
        _registry.Register(_other, EntityKind.Aircraft, false, Meta);
    }

    [Fact]
    public void UsesLocalAxesAndActualSweepNotRotationLimits()
    {
        var radar = new Radar { myActor = _aircraft, isReceivingJamming = true, sweepFov = 14.5f };
        _aircraft.Children.Add(radar);
        _aircraft.transform.ToLocal = v => new Vector3(-v.z, v.y, v.x);
        _adapter.TrackOwner(_aircraft);
        SensorState first = _adapter.Collect(0)[0x100];
        Assert.True(first.Ownship);
        Assert.True(first.ReceivingJamming);
        Assert.True(first.Radar.Active);
        Assert.Equal(-90, first.Radar.Direction.Azimuth);
        Assert.Equal(14.5, first.Radar.WidthDegrees);
        Assert.Null(_adapter.Collect(0.19));
        radar.radarTransform.forward = new Vector3(1, 1, 0);
        var second = _adapter.Collect(0.2)[0x100].Radar;
        Assert.Equal(0, second.Direction.Azimuth);
        Assert.Equal(45, second.Direction.Elevation);
        Assert.Equal(2, _aircraft.Scans);
        // A hitch produces a single observation, no burst to catch up.
        Assert.Single(_adapter.Collect(2));
        Assert.Null(_adapter.Collect(2.01));
    }

    [Fact]
    public void SuspendedRadarAndFalseTracksDoNotCreateSearchOrLockLines()
    {
        var contact = new RadarLockData { actor = _other };
        var fireControl = new LockingRadar { myActor = _aircraft, currentLock = contact };
        var search = new Radar { myActor = _aircraft, haltScanOnLocked = new[] { fireControl } };
        _aircraft.Children.AddRange(new object[] { search, fireControl });
        _adapter.TrackOwner(_aircraft);
        SensorState state = _adapter.Collect(0)[0x100];
        Assert.False(state.Radar.Active);
        Assert.Equal(0x101UL, state.LockId);
        contact.falseId = 32;
        Assert.Empty(_adapter.Collect(1));
        contact.falseId = 0;
        fireControl.hasLock = false;
        Assert.True(_adapter.Collect(2)[0x100].Radar.Active);
        search.haltedForExternalReason = true;
        Assert.Empty(_adapter.Collect(3));
        fireControl.hasLock = true;
        contact.locked = false;
        Assert.Empty(_adapter.Collect(4));
        contact.locked = true;
        _other.alive = false;
        Assert.Empty(_adapter.Collect(5));
        _other.alive = true;
        _registry.Remove(_other, out _);
        Assert.Empty(_adapter.Collect(6));
    }

    [Fact]
    public void IgnoresStowedMissileRadarsForeignOwnersAndUnavailableDishes()
    {
        var smaller = new Radar { myActor = _aircraft, detectionRange = 12000 };
        var larger = new Radar { myActor = _aircraft, detectionRange = 18000 };
        _aircraft.Children.AddRange(new object[]
        {
            smaller, larger,
            new Radar { myActor = _aircraft, isMissile = true },
            new Radar { myActor = _other },
            new Radar { myActor = _aircraft, radarTransform = null },
            new Radar { myActor = _aircraft, sweepFov = float.NaN },
            new Radar { myActor = _aircraft, destroyed = true },
            new Radar { myActor = _aircraft, radarEnabled = false },
            new Radar { myActor = _aircraft, isActiveAndEnabled = false },
            new LockingRadar { myActor = _aircraft, isMissile = true, currentLock = new() { actor = _other } },
            new LockingRadar { myActor = _other, currentLock = new() { actor = _other } }
        });
        _adapter.TrackOwner(_aircraft);
        Assert.Equal(18000, _adapter.Collect(0)[0x100].Radar.RangeMeters);
        larger.isActiveAndEnabled = false;
        Assert.Equal(12000, _adapter.Collect(1)[0x100].Radar.RangeMeters);
        smaller.radarEnabled = false;
        Assert.Empty(_adapter.Collect(2));
    }

    [Theory]
    [InlineData(EntityKind.Aircraft)]
    [InlineData(EntityKind.Ground)]
    [InlineData(EntityKind.Sea)]
    public void DynamicPodsAppearImmediatelyAndOnlyExplicitActorsBecomeAimReferences(EntityKind kind)
    {
        var source = new Actor();
        ulong id = _registry.Register(source, kind, false, Meta).ObjectId;
        _adapter.TrackOwner(source);
        Assert.Empty(_adapter.Collect(0));
        source.Jammer = new();
        var pod = new RadarJammer { jActor = source.Jammer };
        var a = new Tx { rj = pod, targetMode = Tx.TargetModes.ARAD, aradTarget = _aircraft };
        var b = new Tx { rj = pod, mode = RadarJammer.TransmitModes.DRFM, emBand = EMBands.Low | EMBands.Mid,
            targetMode = Tx.TargetModes.TSD, tsdTarget = new() { actor = _other } };
        source.Jammer.Active.AddRange(new[] { a, b });
        var state = _adapter.Collect(1)[id];
        Assert.Equal(2, state.Count);
        Assert.False(state.Ownship);
        Assert.Equal(0UL, state.LockId);
        Assert.Equal(0x100UL, state.Transmitters[0].TargetId);
        Assert.Equal(0x101UL, state.Transmitters[1].TargetId);
        Assert.Equal(6, state.Transmitters[1].BandMask);
        Assert.Equal(JammerMode.Drfm, state.Transmitters[1].Mode);
        Assert.Equal(75, state.Transmitters[0].PowerPercent);
        Assert.Equal(90, state.Transmitters[0].WidthDegrees);
        Assert.Equal(45, state.Transmitters[0].Direction.Value.Azimuth);
        a.targetMode = Tx.TargetModes.GPS;
        b.isTransmitting = false;
        Assert.Equal(0UL, Assert.Single(_adapter.Collect(2)[id].Transmitters).TargetId);
        a.targetMode = Tx.TargetModes.TGP;
        Assert.Equal(0UL, _adapter.Collect(3)[id].Transmitters[0].TargetId);
        Assert.Equal(0x100UL, state.Transmitters[0].TargetId);
        pod.isActiveAndEnabled = false;
        Assert.Empty(_adapter.Collect(4));
        pod.isActiveAndEnabled = true;
        source.Jammer = null;
        Assert.Empty(_adapter.Collect(5));
    }

    [Fact]
    public void InvalidTransmissionsDoNotMaskGoodOnesAndMissingDirectionIsExplicit()
    {
        _aircraft.Jammer = new();
        var p = new RadarJammer { jActor = _aircraft.Jammer, directionalPower = 0 };
        var badDirection = new Tx { rj = p, ThrowOnDirection = true };
        _aircraft.Jammer.Active.AddRange(new[]
        {
            null, new Tx(), new Tx { rj = p, isTransmitting = false }, new Tx { rj = p, power = 0 },
            new Tx { rj = p, power = float.PositiveInfinity }, new Tx { rj = new RadarJammer() },
            badDirection, new Tx { rj = p, mode = RadarJammer.TransmitModes.SAS }
        });
        _adapter.TrackOwner(_aircraft);
        var state = _adapter.Collect(0)[0x100];
        Assert.Equal(2, state.Count);
        Assert.Null(state.Transmitters[0].Direction);
        Assert.Equal(JammerMode.Sas, state.Transmitters[1].Mode);
        Assert.True(state.Transmitters[1].Direction.HasValue);
        Assert.Equal(0, state.Transmitters[1].WidthDegrees);
        for (int i = 0; i < 50; i++) _aircraft.Jammer.Active.Add(new Tx { rj = p });
        Assert.Equal(SensorState.MaxTransmitters, _adapter.Collect(1)[0x100].Count);
        Assert.Single(Logger.Messages);
        _aircraft.alive = false;
        Assert.Empty(_adapter.Collect(2));
    }

    [Fact]
    public void NewComponentsAreRediscoveredAndRemovedOrPromotedActorsDoNotKeepOldIds()
    {
        _other.ThrowOnScan = true;
        _adapter.TrackOwner(_other);
        Assert.Empty(_adapter.Collect(0));
        _other.ThrowOnScan = false;
        _other.Children.Add(new Radar { myActor = _other });
        Assert.Empty(_adapter.Collect(5));
        Assert.Null(_adapter.Collect(5.05));
        Assert.True(_adapter.Collect(5.25).ContainsKey(0x101));
        _registry.Remove(_aircraft, out _);
        Assert.True(_registry.PromoteToOwnship(_other, Meta, out _, out TrackedEntity promoted));
        var sample = _adapter.Collect(6);
        Assert.False(sample.ContainsKey(0x101));
        Assert.True(sample[promoted.ObjectId].Ownship);
        _adapter.UntrackOwner(_other);
        Assert.Empty(_adapter.Collect(7));
    }

    [Fact]
    public void DiscoveryCostIsSpreadOverRecorderTicks()
    {
        var actors = Enumerable.Range(0, 160).Select(_ => new Actor()).ToArray();
        foreach (Actor actor in actors)
        {
            _registry.Register(actor, EntityKind.Ground, false, Meta);
            _adapter.TrackOwner(actor);
        }
        _adapter.UntrackOwner(actors[159]);
        _adapter.Collect(0);
        Assert.Equal(4, actors.Count(a => a.Scans > 0));
        for (int i = 1; i < 40; i++) _adapter.Collect(i / 40.0);
        Assert.Equal(159, actors.Count(a => a.Scans == 2));
        Assert.Equal(0, actors[159].Scans);
    }
}
