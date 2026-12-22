using System;
using System.Collections.Generic;
using VTOLVRTacviewSPRecorder.Core;

namespace VTOLVRTacviewSPRecorder.Main;

/// <summary>
/// Spreads periodic owner component re-scans over many sampling ticks.
///
/// A re-scan walks an actor hierarchy with GetComponentsInChildren. Doing that
/// for every actor in one frame produced a periodic hitch in large missions,
/// so a cycle snapshots the active owners once and the adapter then drains a
/// small per-tick budget from the queue.
/// </summary>
internal sealed class OwnerReconciliationQueue
{
    // At the 40 Hz sampling tick this finishes a cycle in about one second,
    // well inside the five-second resync interval.
    private const int SpreadTicks = 40;
    private const int MinimumOwnersPerTick = 2;

    private readonly HashSet<Actor> _snapshot =
        new HashSet<Actor>(ReferenceEqualityComparer.Instance);
    private readonly Queue<Actor> _pending = new Queue<Actor>();
    private int _ownersPerTick = MinimumOwnersPerTick;
    private int _remainingThisTick;

    /// <summary>
    /// Starts a new cycle. Owners that were queued by an earlier cycle and are
    /// still pending are discarded; the new snapshot supersedes them.
    /// </summary>
    public void BeginCycle(List<Actor> activeActors, Func<Actor, Actor> normalize)
    {
        if (activeActors == null)
        {
            throw new ArgumentNullException(nameof(activeActors));
        }

        _snapshot.Clear();
        _pending.Clear();
        for (int index = 0; index < activeActors.Count; index++)
        {
            Actor owner = normalize == null ? activeActors[index] : normalize(activeActors[index]);
            if (owner != null && _snapshot.Add(owner))
            {
                _pending.Enqueue(owner);
            }
        }

        _ownersPerTick = Math.Max(
            MinimumOwnersPerTick,
            (_pending.Count + SpreadTicks - 1) / SpreadTicks);
    }

    /// <summary>True when the latest cycle snapshot contained this owner.</summary>
    public bool IsInSnapshot(Actor owner)
    {
        return !ReferenceEquals(owner, null) && _snapshot.Contains(owner);
    }

    /// <summary>Drops an owner that was removed after the snapshot was taken.</summary>
    public void Forget(Actor owner)
    {
        if (!ReferenceEquals(owner, null))
        {
            _snapshot.Remove(owner);
        }
    }

    public void BeginTick()
    {
        _remainingThisTick = _ownersPerTick;
    }

    /// <summary>
    /// Returns the next owner to re-scan in this tick, skipping owners that
    /// were destroyed or removed since the cycle snapshot.
    /// </summary>
    public bool TryDequeue(out Actor owner)
    {
        while (_remainingThisTick > 0 && _pending.Count > 0)
        {
            Actor candidate = _pending.Dequeue();
            if (candidate == null || !_snapshot.Contains(candidate))
            {
                continue;
            }

            _remainingThisTick--;
            owner = candidate;
            return true;
        }

        owner = null;
        return false;
    }

    public void Clear()
    {
        _snapshot.Clear();
        _pending.Clear();
        _remainingThisTick = 0;
    }
}
