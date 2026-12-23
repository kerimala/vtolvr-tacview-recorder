# Radar and electronic warfare

The [0.7.0-beta.1 community beta](https://github.com/kerimala/vtolvr-tacview-recorder/releases/tag/v0.7.0-beta.1)
records supported sensors automatically during
single-player missions. The recorder writes standard radar fields and
messages into the same ACMI as the flight. Its optional **VTOL VR Sensors**
Lua add-on draws the EW geometry inside Tacview. No separate viewer, online
service, custom 3D model or extra in-game plugin is required.

## Try it in Tacview

1. Install the [add-on](../tacview/VTOL-VR-Sensors/README.md) in Tacview
   1.9.5 or later. This is separate from installing the game DLL.
2. Open [VTOL-VR-Radar-and-EW.acmi](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Radar-and-EW.acmi).
   Select the blue EF-24G and zoom out.
3. Seek to 6 s for a cyan search beam and pink NOISE transmission. At 12 s
   the aircraft banks 25° while two transmitters aim in different directions.
   The amber line is a radar lock. At 23 s the test ship transmits in SAS
   mode and the player's radar reports interference. At 37 s everything
   is off. Rewind to 11 s to check the lock returns.
4. Change the selected object to see its search radar and status. Toggle
   other sweeps, locks, EW and the status display in **Add-ons → VTOL VR
   Sensors**. The event log also records transmission program changes,
   player lock changes and player radar interference transitions.

The 40 s scenario is fictional. It exercises the real writer. Earlier
recordings cannot be upgraded to add missing sensors. Tacview's own
telemetry displays vary by [edition](https://www.tacview.net/features/comparison/en/).
The add-on uses the documented Lua SDK and reads the loaded file only.

## What the recorder observes

These are read-only observations from the installed VTOL VR 1.13.4
managed assembly (Steam build 25514272). The adapter does not invoke detection, target acquisition,
power, countermeasure or transmission controls.

| Source | Recorded meaning |
| --- | --- |
| `Radar.radarTransform.forward`, `sweepFov`, `detectionRange` | Instantaneous direction, full circular aperture in degrees and configured scan limit in meters. The configured limit does not predict whether the radar detects a particular object. |
| `Radar.radarEnabled`, `haltedForExternalReason`, `haltScanOnLocked` | An inactive, destroyed, suspended or missile-mounted search set emits no sweep. Locking radars are read independently. |
| `LockingRadar.IsLocked()`, `currentLock.locked`, `currentLock.falseId` and `currentLock.actor` | Only a confirmed lock on a live recorded actor. A positive false-contact ID, a search hit or an ordinary TWS designation does not create a lock line. |
| `JammerActor.GetJammerActor`, `activeTransmitterCount`, `GetActiveTransmitter` | Current transmissions across attached pods and onboard or ground sources. The transmitter must be sending with positive power on an enabled jammer belonging to the source. |
| `JTransmitter.transmitDirection`, `mode`, `emBand` and `power` | Predicted world aim, NOISE/DRFM/SAS program, band mask and percentage setting. A real ARAD or TSD actor can supply an aim reference. GPS and TGP points have no inferred actor. |
| `Radar.isReceivingJamming` | The game's own indication on an operating search set. It can persist after a transmission ends. This does not identify a particular emitter or prove successful deception. |

The sampling interval is 0.2 s, independent of movement. Discovery walks
are spread over approximately 40 recorder ticks and repeated about every
five seconds. Player equipment is scanned on registration. An arriving AI
radar can have a short discovery delay. The live jammer registry is checked
on each sensor sample. Shorter pulses and changes between samples can be
missed. A DRFM guide represents the selected active program, not individual
retransmitted pulses or the positions of false targets.

Each tracked platform uses the longest-range valid search set and the first
confirmed recorded lock in component order. The first eight active
transmitters are recorded independently. Components inherited from a child
actor or a missile are excluded. Modded vehicles need compatible game
components. Removing an actor invalidates links to it immediately, even
between sensor ticks. A replacement aircraft gets its own recording ID.

## Geometry and file format

The [ACMI 2.2 specification](https://raia-software-inc.gitbook.io/tacview/technical-documentation/acmi-telemetry-file-format)
defines `RadarMode`, `RadarAzimuth`, `RadarElevation`, `RadarRange`,
`RadarHorizontalBeamwidth`, `RadarVerticalBeamwidth`, `LockedTargetMode`
and `LockedTarget`. Azimuth and elevation are relative to the carrier's
attitude. The adapter transforms the world direction into Unity local
coordinates (right, up, forward) before measuring the angles. The Lua
overlay applies roll, pitch and yaw and uses Tacview local −Z as forward.
The emitter origin is the recorded platform reference point. Small pod or
dish mounting offsets are ignored. At apertures of 180° and above the
overlay draws the boundary on a sphere. A 360° search has no single aim
axis. A narrow set shows its instantaneous beam, not the whole volume it
can scan over time.

Tacview has no dedicated jammer cone property. Each sensor-bearing platform
has a `VTOLEW` text sample with a version and receive flag, followed by
zero or more semicolon-separated records. Each record contains the mode,
band mask (Low 2, Mid 4, High 8), power percentage (−1 if unknown), relative
azimuth and elevation in degrees (`?` if unavailable), full guide aperture
in degrees and hexadecimal aim ID (0 if unknown). For example,
`VTOLEW=1:0;NOISE:2:60:-21.3:-30.7:44.4:3B2;DRFM:8:40:19.1:17.8:26.3:2A1`.
The next sample replaces the whole list. `1:0` clears the transmissions
and receive flag. Repeated samples and unchanged native fields are omitted.

VTOL VR models directional gain as `cos(angle)^n` in the forward hemisphere,
where `n` is `RadarJammer.directionalPower`. The guide's full width is
`2 × acos(0.5^(1/n))`, converted to degrees. This illustrates the half-gain
contour of the directional term. It excludes leakage, path loss, masking
and receiver behavior. The pod's mechanical field of regard is not the
beam width. If no exponent is available, only the direction is drawn.
If the direction is also missing, the transmission is still logged.
**The 10 km guide length is a drawing convention.** The game exposes no
single fixed effective range for these transmissions.

## Validation

Generate a fresh fixture from the repository root with
`dotnet run -c Release --project tools/SyntheticAcmi -- --sensors artifacts/VTOL-VR-Radar-and-EW.acmi`.
The generator uses the same writer as the mod and reads no recordings.

- Tacview 1.9.5.201 imported and re-saved the synthetic flight. Its Lua
  interface returned the expected radar fields, lock IDs, custom text
  samples and transitions. Render callbacks at 12 s submitted two EW cones
  and one lock line. At 37 s they submitted none. Rewinding to 11 s restored
  both cones and the lock. After the round trip, all 201 timestamps matched
  the original geometry to the nearest meter. The selected aircraft had
  115 search samples. The scene had 75 lock samples and 135 EW samples
  across all emitters. The EW centerlines were within 0.15° of the targets
  at 12 s and within 0.26° over the full scenario. A separate fixture
  exercised 180°, 270° and 360° search angles in both playback directions.
  These checks cover submitted geometry. The final pixels still need a
  visual check in Tacview.
- Property lookups allow one microsecond for UTC rounding at a sample
  boundary. The pose remains at the requested time. When Tacview omits
  a static zero attitude on Save, a marked platform with valid native
  coordinates and zero angles keeps its original north-facing orientation.
- A .NET Framework Release harness compared 11 alternating pairs after
  warm-up. It simulated 600 s at 40 ticks/s with 12 aircraft, 148 surface
  actors, eight scanning radars, two cycling locks and three continuous
  transmitters. The median for 24,000 ticks rose from 60.34 to 116.90 ms
  with sensor collection and serialization. The additional 879,316 ASCII
  bytes correspond to about 1.47 kB/s. A separate idle run produced zero
  extra bytes. The harness used test doubles and a counting writer.
  Unity hierarchy costs, real disk I/O and headset frame times require
  a live flight.

### Remaining in-game checks

- [ ] Compare the search axis and elevation with a cockpit display in
      level and banked flight. Suspend search, acquire a lock, switch
      targets, unlock and confirm no stale line remains.
- [ ] Exercise simultaneous pods, mode and band changes, power changes,
      geographic aiming and jettison. Compare the receiver indication
      separately. Check an AI platform and a ground or ship emitter.
- [ ] Verify first-person VR performance in a busy mission, then respawn
      and leave normally. Confirm the final ACMI and inspect the overlay
      in Tacview. Check multiplayer still creates no recording.
