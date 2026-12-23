using System;
using System.Collections.Generic;
using UnityEngine;
using VTOLVRTacviewSPRecorder.Core;

namespace VTOLVRTacviewSPRecorder.Main;

/// <summary>Reads existing sensor state on Unity's thread. Never initiates a scan or lock.</summary>
internal sealed class VtolSensorAdapter
{
    internal const double SampleInterval = 0.2;
    private const double DiscoveryInterval = 5;
    private readonly EntityRegistry _registry;
    private readonly Dictionary<Actor, Source> _sources =
        new Dictionary<Actor, Source>(Core.ReferenceEqualityComparer.Instance);
    private readonly Queue<Source> _pending = new Queue<Source>();
    private readonly Dictionary<ulong, SensorState> _frame = new Dictionary<ulong, SensorState>();
    private readonly List<JammerBeam> _beams = new List<JammerBeam>(SensorState.MaxTransmitters);
    private double _nextSample;
    private double _nextWarning;

    public VtolSensorAdapter(EntityRegistry registry)
    {
        _registry = registry;
    }

    public void TrackOwner(Actor actor)
    {
        if (actor == null || _sources.ContainsKey(actor))
        {
            return;
        }

        var source = new Source(actor);
        _sources.Add(actor, source);
        if (_registry.TryGet(actor, out TrackedEntity entity) && entity.IsOwnship)
        {
            Discover(source, Time.realtimeSinceStartupAsDouble);
        }
        else
        {
            _pending.Enqueue(source);
        }
    }

    public void UntrackOwner(Actor actor)
    {
        if (!ReferenceEquals(actor, null))
        {
            _sources.Remove(actor);
        }
    }

    // The returned complete sample is consumed synchronously by the writer.
    // Null skips this tick without resetting the previous readings.
    public Dictionary<ulong, SensorState> Collect(double now)
    {
        // Spread the two hierarchy walks over ~40 recorder ticks even when
        // hundreds of units spawn together. New pods are found independently
        // via the game's live transmitter registry, without a hierarchy walk.
        int budget = Math.Max(2, (_sources.Count + 39) / 40);
        while (_pending.Count != 0 && budget-- > 0)
        {
            Source source = _pending.Dequeue();
            if (source.Owner != null && _sources.TryGetValue(source.Owner, out Source current) &&
                ReferenceEquals(source, current))
            {
                Discover(source, now);
            }
        }

        if (now < _nextSample)
        {
            return null;
        }
        _nextSample = _nextSample > 0 && now - _nextSample < SampleInterval
            ? _nextSample + SampleInterval : now + SampleInterval;

        _frame.Clear();
        foreach (Source source in _sources.Values)
        {
            Actor actor = source.Owner;
            if (actor == null || !_registry.TryGet(actor, out TrackedEntity entity))
            {
                continue;
            }
            if (now >= source.NextDiscovery)
            {
                source.NextDiscovery = double.PositiveInfinity;
                _pending.Enqueue(source);
            }

            try
            {
                if (!actor.alive || !actor.isActiveAndEnabled)
                {
                    continue;
                }
                SensorState state = Sample(source, entity.IsOwnship, now);
                if (state.Active)
                {
                    _frame[entity.ObjectId] = state;
                }
            }
            catch (Exception ex)
            {
                Warn(now, ex);
            }
        }
        return _frame;
    }

    private void Discover(Source source, double now)
    {
        source.NextDiscovery = now + DiscoveryInterval;
        try
        {
            source.Owner.GetComponentsInChildren(true, source.Radars);
            source.Owner.GetComponentsInChildren(true, source.Locks);
        }
        catch (Exception ex)
        {
            source.Radars.Clear();
            source.Locks.Clear();
            Warn(now, ex);
        }
    }

    private SensorState Sample(Source source, bool ownship, double now)
    {
        Actor actor = source.Owner;
        RadarSweep sweep = default;
        bool receiving = false;
        ulong lockId = 0;
        foreach (Radar radar in source.Radars)
        {
            if (radar == null || radar.myActor != actor || radar.isMissile ||
                !radar.isActiveAndEnabled || !radar.radarEnabled || radar.destroyed ||
                radar.haltedForExternalReason || HaltedForLock(radar))
            {
                continue;
            }

            receiving |= radar.isReceivingJamming;
            // ACMI has one native beam per object. Prefer a valid, long-range
            // search set and keep the first on ties. Use the actual dish axis.
            if (radar.radarTransform != null && radar.detectionRange > sweep.RangeMeters)
            {
                RadarSweep candidate = RadarSweep.Create(
                    RelativeDirection(actor, radar.radarTransform.forward),
                    radar.detectionRange, radar.sweepFov);
                if (candidate.Active)
                {
                    sweep = candidate;
                }
            }
        }

        foreach (LockingRadar sensor in source.Locks)
        {
            if (sensor == null || sensor.myActor != actor || sensor.isMissile ||
                !sensor.isActiveAndEnabled)
            {
                continue;
            }
            RadarLockData data = sensor.currentLock;
            if (data != null && data.locked && data.falseId <= 0 && sensor.IsLocked())
            {
                lockId = TargetId(actor, data.actor);
                if (lockId != 0) break;
            }
        }

        _beams.Clear();
        try
        {
            JammerActor jammer = JammerActor.GetJammerActor(actor);
            if (jammer != null)
            {
                int count = jammer.activeTransmitterCount;
                for (int i = 0; i < count && _beams.Count < SensorState.MaxTransmitters; i++)
                {
                    ReadTransmitter(actor, jammer, jammer.GetActiveTransmitter(i), now);
                }
            }
        }
        catch (Exception ex)
        {
            Warn(now, ex);
        }

        return new SensorState(sweep, lockId, receiving, _beams.Count == 0 ? null : _beams.ToArray(), ownship);
    }

    private static bool HaltedForLock(Radar radar)
    {
        if (radar.haltScanOnLocked != null)
        {
            foreach (LockingRadar sensor in radar.haltScanOnLocked)
            {
                if (sensor != null && sensor.currentLock != null && sensor.IsLocked())
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void ReadTransmitter(Actor actor, JammerActor owner, RadarJammer.JTransmitter tx, double now)
    {
        if (tx == null || !tx.isTransmitting || tx.rj == null || tx.rj.jActor != owner ||
            !tx.rj.isActiveAndEnabled || !(tx.power > 0) || float.IsInfinity(tx.power))
        {
            return;
        }

        JammerMode mode;
        switch (tx.mode)
        {
            case RadarJammer.TransmitModes.NOISE: mode = JammerMode.Noise; break;
            case RadarJammer.TransmitModes.DRFM: mode = JammerMode.Drfm; break;
            case RadarJammer.TransmitModes.SAS: mode = JammerMode.Sas; break;
            default: mode = JammerMode.Unknown; break;
        }

        BeamDirection? direction = null;
        ulong target = 0;
        try
        {
            // The game predicts the aim point for moving emitters. Do not
            // infer transmission from a selected target or the pod's FOV.
            direction = RelativeDirection(actor, tx.transmitDirection);
            switch (tx.targetMode)
            {
                case RadarJammer.JTransmitter.TargetModes.ARAD:
                    target = TargetId(actor, tx.aradTarget);
                    break;
                case RadarJammer.JTransmitter.TargetModes.TSD:
                    target = TargetId(actor, tx.tsdTarget?.actor);
                    break;
            }
        }
        catch (Exception ex)
        {
            // Preserve a confirmed transmission even without valid geometry.
            Warn(now, ex);
        }

        _beams.Add(new JammerBeam(mode, (int)tx.emBand, tx.power, direction,
            tx.rj.directionalPower, target));
    }

    private static BeamDirection? RelativeDirection(Actor actor, Vector3 world)
    {
        Vector3 local = actor.transform.InverseTransformDirection(world);
        return BeamDirection.FromLocal(local.x, local.y, local.z);
    }

    private ulong TargetId(Actor owner, Actor target)
    {
        return target != null && target != owner && target.alive && target.isActiveAndEnabled &&
            _registry.TryGet(target, out TrackedEntity contact) ? contact.ObjectId : 0;
    }

    private void Warn(double now, Exception ex)
    {
        if (now >= _nextWarning)
        {
            _nextWarning = now + 10;
            LogWarn($"Optional radar/EW sample incomplete: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private sealed class Source
    {
        public readonly Actor Owner;
        public readonly List<Radar> Radars = new List<Radar>();
        public readonly List<LockingRadar> Locks = new List<LockingRadar>();
        public double NextDiscovery = double.PositiveInfinity;

        public Source(Actor actor) { Owner = actor; }
    }
}
