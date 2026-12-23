using System;
using System.Collections.Generic;

namespace VTOLVRTacviewSPRecorder.Core;

public sealed partial class TacviewEntityWriter
{
    private Dictionary<ulong, SensorState> _lastSensors = new Dictionary<ulong, SensorState>();
    private Dictionary<ulong, SensorState> _nextSensors = new Dictionary<ulong, SensorState>();

    // Null means "between samples". An empty sample means "all emitters off".
    // Even between samples, a deleted contact must immediately drop out of
    // the lock and EW target fields. Never reuse historical missile links here.
    private bool StageSensors(Dictionary<ulong, SensorState> sample)
    {
        if (sample == null && (_lastSensors.Count == 0 ||
            _seenFrameObjectIds.Count == _frameUpsertObjectIds.Count))
        {
            return false;
        }

        _nextSensors.Clear();
        foreach (var pair in sample ?? _lastSensors)
        {
            if (!SensorObjectIsLive(pair.Key))
            {
                continue;
            }

            SensorState state = FilterSensorTargets(pair.Key, pair.Value);
            if (state.Active)
            {
                _nextSensors.Add(pair.Key, state);
                _lastSensors.TryGetValue(pair.Key, out SensorState previous);
                AppendSensorChanges(pair.Key, in state, in previous);
            }
        }

        foreach (var pair in _lastSensors)
        {
            if (!_nextSensors.ContainsKey(pair.Key) && SensorObjectIsLive(pair.Key))
            {
                AppendSensorChanges(pair.Key, default, pair.Value);
            }
        }
        return true;
    }

    private bool SensorObjectIsLive(ulong id) =>
        id != 0 && (_frameUpsertObjectIds.Contains(id) ||
            (_lastSnapshots.ContainsKey(id) && !_seenFrameObjectIds.Contains(id)));

    private SensorState FilterSensorTargets(ulong source, in SensorState state)
    {
        ulong target = state.LockId;
        if (target == source || !SensorObjectIsLive(target))
        {
            target = 0;
        }

        JammerBeam[] beams = state.Transmitters;
        for (int i = 0; i < state.Count; i++)
        {
            ulong id = beams[i].TargetId;
            if (id != 0 && (id == source || !SensorObjectIsLive(id)))
            {
                if (ReferenceEquals(beams, state.Transmitters))
                {
                    beams = (JammerBeam[])beams.Clone();
                }
                beams[i] = beams[i].WithoutTarget();
            }
        }
        return new SensorState(state.Radar, target, state.ReceivingJamming, beams, state.Ownship);
    }

    private void AppendSensorChanges(ulong id, in SensorState current, in SensorState previous)
    {
        RadarSweep radar = current.Radar;
        RadarSweep last = previous.Radar;
        bool moved = radar.Active &&
            (!last.Active || radar.Direction.Azimuth != last.Direction.Azimuth ||
             radar.Direction.Elevation != last.Direction.Elevation);
        bool range = radar.Active && radar.RangeMeters != last.RangeMeters;
        bool width = radar.Active && radar.WidthDegrees != last.WidthDegrees;
        bool lockChanged = current.LockId != previous.LockId;
        bool rxChanged = current.ReceivingJamming != previous.ReceivingJamming;
        bool programChanged = current.Count != previous.Count;
        bool beamChanged = false;
        for (int i = 0; i < current.Count && !programChanged; i++)
        {
            JammerBeam a = current.Transmitters[i];
            JammerBeam b = previous.Transmitters[i];
            programChanged = a.Mode != b.Mode || a.BandMask != b.BandMask;
            beamChanged |= a.Direction?.Azimuth != b.Direction?.Azimuth ||
                a.Direction?.Elevation != b.Direction?.Elevation ||
                a.WidthDegrees != b.WidthDegrees || a.PowerPercent != b.PowerPercent ||
                a.TargetId != b.TargetId;
        }

        if (!moved && !range && !width && radar.Active == last.Active && !lockChanged &&
            !rxChanged && !programChanged && !beamChanged)
        {
            return;
        }

        string source = id.ToString("X", Invariant);
        _frame.Append(source);
        if (radar.Active != last.Active)
        {
            _frame.Append(radar.Active ? ",RadarMode=1" : ",RadarMode=0");
        }
        if (moved)
        {
            AppendReading("RadarAzimuth", radar.Direction.Azimuth,
                last.Active ? last.Direction.Azimuth : (double?)null);
            AppendReading("RadarElevation", radar.Direction.Elevation,
                last.Active ? last.Direction.Elevation : (double?)null);
        }
        if (range)
        {
            AppendReading("RadarRange", radar.RangeMeters, null);
        }
        if (width)
        {
            AppendReading("RadarHorizontalBeamwidth", radar.WidthDegrees, null);
            AppendReading("RadarVerticalBeamwidth", radar.WidthDegrees, null);
        }
        if (lockChanged)
        {
            if (current.LockId == 0)
            {
                _frame.Append(",LockedTargetMode=0,LockedTarget=");
            }
            else
            {
                _frame.Append(",LockedTargetMode=1,LockedTarget=").Append(current.LockId.ToString("X", Invariant));
            }
        }

        // A versioned text sample is also the add-on's per-object marker.
        // Keep the radar and real locks in their native Tacview fields.
        if (!previous.Active || rxChanged || programChanged || beamChanged)
        {
            _frame.Append(current.ReceivingJamming ? ",VTOLEW=1:1" : ",VTOLEW=1:0");
            for (int i = 0; i < current.Count; i++)
            {
                AppendTransmitter(current.Transmitters[i]);
            }
        }
        _frame.Append('\n');

        if (programChanged)
        {
            _frame.Append("0,Event=Message|").Append(source).Append("|EW");
            if (current.Count == 0)
            {
                _frame.Append(" transmission ended");
            }
            for (int i = 0; i < current.Count; i++)
            {
                JammerBeam beam = current.Transmitters[i];
                _frame.Append(i == 0 ? " " : " + ").Append(ModeName(beam.Mode));
                if ((beam.BandMask & 2) != 0) _frame.Append(" Low");
                if ((beam.BandMask & 4) != 0) _frame.Append(" Mid");
                if ((beam.BandMask & 8) != 0) _frame.Append(" High");
            }
            _frame.Append('\n');
        }
        if (current.Ownship || previous.Ownship)
        {
            if (rxChanged)
            {
                _frame.Append("0,Event=Message|").Append(source).Append(current.ReceivingJamming
                    ? "|Radar reports jamming\n" : "|Radar jamming indication cleared\n");
            }
            if (lockChanged)
            {
                _frame.Append("0,Event=Message|").Append(source);
                if (current.LockId == 0)
                {
                    _frame.Append("|Radar lock cleared\n");
                }
                else
                {
                    _frame.Append('|').Append(current.LockId.ToString("X", Invariant)).Append("|Radar lock\n");
                }
            }
        }
    }

    private void AppendTransmitter(in JammerBeam beam)
    {
        _frame.Append(';').Append(ModeName(beam.Mode)).Append(':')
            .Append(beam.BandMask.ToString(Invariant)).Append(':')
            .Append(beam.PowerPercent.ToString(Invariant)).Append(':');
        if (beam.Direction.HasValue)
        {
            _frame.Append(beam.Direction.Value.Azimuth.ToString("0.#", Invariant)).Append(':')
                .Append(beam.Direction.Value.Elevation.ToString("0.#", Invariant));
        }
        else
        {
            _frame.Append("?:?");
        }
        _frame.Append(':').Append(beam.WidthDegrees.ToString("0.#", Invariant))
            .Append(':').Append(beam.TargetId.ToString("X", Invariant));
    }

    private static string ModeName(JammerMode mode)
    {
        switch (mode)
        {
            case JammerMode.Noise: return "NOISE";
            case JammerMode.Drfm: return "DRFM";
            case JammerMode.Sas: return "SAS";
            default: return "TX";
        }
    }
}
