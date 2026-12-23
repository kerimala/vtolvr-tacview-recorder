using UnityEngine;

namespace UnityEngine
{
    public readonly struct Vector3
    {
        public readonly float x, y, z;
        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
    }

    public sealed partial class Transform
    {
        public Vector3 forward = new(0, 0, 1);
        public Func<Vector3, Vector3> ToLocal = v => v;
        public Vector3 InverseTransformDirection(Vector3 world) => ToLocal(world);
    }
}

public sealed partial class Actor
{
    public Transform transform = new();
    public List<object> Children = new();
    public JammerActor Jammer;
    public int Scans;
    public bool ThrowOnScan;
    public void GetComponentsInChildren<T>(bool includeInactive, List<T> result)
    {
        Scans++;
        if (ThrowOnScan) throw new InvalidOperationException("component unavailable");
        result.Clear();
        foreach (object child in Children)
            if (child is T sensor) result.Add(sensor);
    }
}

public sealed class Radar
{
    public Actor myActor;
    public bool isActiveAndEnabled = true, radarEnabled = true;
    public bool destroyed, isMissile, haltedForExternalReason, isReceivingJamming;
    public Transform radarTransform = new();
    public float detectionRange = 45000, sweepFov = 10;
    public LockingRadar[] haltScanOnLocked;
}

public sealed class LockingRadar
{
    public Actor myActor;
    public bool isActiveAndEnabled = true, hasLock = true, isMissile;
    public RadarLockData currentLock;
    public bool IsLocked() => hasLock && currentLock.actor != null;
}

public sealed class RadarLockData
{
    public bool locked = true;
    public Actor actor;
    public int falseId;
}

[Flags]
public enum EMBands { Low = 2, Mid = 4, High = 8 }

public sealed class JammerActor
{
    public List<RadarJammer.JTransmitter> Active = new();
    public int activeTransmitterCount => Active.Count;
    public RadarJammer.JTransmitter GetActiveTransmitter(int i) => Active[i];
    public static JammerActor GetJammerActor(Actor actor) => actor.Jammer;
}

public sealed class RadarJammer
{
    public JammerActor jActor;
    public bool isActiveAndEnabled = true;
    public float directionalPower = 2;
    public enum TransmitModes { NOISE, DRFM, SAS }

    public sealed class JTransmitter
    {
        public RadarJammer rj;
        public enum TargetModes { None, ARAD, GPS, TGP, TSD }
        public TargetModes targetMode;
        public Actor aradTarget;
        public sealed class TsdContact { public Actor actor; }
        public TsdContact tsdTarget;
        public bool isTransmitting = true;
        public TransmitModes mode;
        public EMBands emBand = EMBands.High;
        public float power = 0.75f;
        public bool ThrowOnDirection;
        public Vector3 Aim = new(1, 0, 1);
        public Vector3 transmitDirection => ThrowOnDirection
            ? throw new InvalidOperationException("aim lost") : Aim;
    }
}
