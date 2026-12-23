# Community beta validation

## 0.7.0-beta.1 radar and electronic warfare

Debug and Release each passed **263 core tests and 90 lifecycle tests**
against the public source tree. Both builds completed with zero warnings
and deployment disabled. All seven viewer tests and the Lua 5.3 sensor
overlay tests passed. The Tacview example and its compressed round trip
produced the same rounded coordinates at all 201 sample times.

Run both .NET suites, build with `DeployMod=false` and run the viewer tests
as described below. The sensor tests cover the writer, target lifetimes,
intermittent data and the production adapter against native test doubles.
Run `lua5.3 tests/SensorOverlay.test.lua` from the repository root to check
the production add-on against a small Lua SDK double. See the
[sensor validation matrix](docs/RADAR_AND_EW.md#validation) for Tacview
playback, measurements and the pending live checks.

## 0.6.0-beta.1 player instruments and flight review

The mod built in Debug and Release against VTOL VR 1.13.4 with warnings
treated as errors and deployment off. Both configurations passed **251 Core
and 81 lifecycle tests**. The six standalone parser tests also passed.
Run `node --test tests/FlightReview.test.cjs` with Node 22 or newer.

The [telemetry checks](docs/FLIGHT_TELEMETRY.md#offline-validation) cover
the game conversion helpers, the Release writer, a synthetic training
circuit, historical flight imports and a replay benchmark. The remaining
[live checks](docs/FLIGHT_TELEMETRY.md#live-validation) need an actual
mission, cockpit comparison and Tacview playback.

## 0.6.0 preparation on 2026-12-22

Debug and Release each passed **237 Core and 62 lifecycle tests**. The net472
mod built in both configurations with warnings treated as errors and deployment
disabled. A separate .NET Framework run against the Release assembly exercised
both writers in 25 batches of 24 simultaneous starts with matching timestamps
and long mission names. All 600 files finalized and all 25 pre-existing
temporary files retained their original contents.

For a reproducibility check, compare the Release DLL and PDB from a local
checkout with the same files built from a clean Git export using the same SDK,
game assemblies and Mod Loader. Release symbols use mapped paths with Source
Link disabled so a private checkout does not contribute its absolute source
path or repository URL. The ZIP and Workshop staging folder exclude symbols.

The installed VTOL VR 1.13.4 Akutan scene contains 35 terrain colliders in
34 grid platoons under `Platoons/akutan2`. The previous ancestor check matched
none. The corrected check matched all 35, including the nested `.037` tile.
An offline check used the installed meshes in memory, applied the game's
`GridPlatoon.Start` placement using `spawnInGrid` and the 500 m tile size,
then ran the production layout prediction, worker and height quantization.
For each of four simulated origin offsets, 1,146,879 triangles yielded all
258,064 samples of the 508 × 508 raster. Using serialized transforms alone
before grid placement produced overlaps and was correctly rejected.

This checks scene structure and raster math. A live flight is still needed
to check runtime object availability, GPS alignment, startup latency and
playback in Tacview. No game assets are bundled with the tests.

Lifecycle tests simulate a normal application quit, including during terrain
discovery and when finalization throws. They exercise the 20-probe fallback,
unknown multiplayer state and retry limits after transient native errors.
On the next live test, also quit normally from an active flight and check for
one finalized ACMI. Forced process termination does not run Unity's quit event.

## 0.5.2-beta.1 native lifecycle

The recorder uses native Unity/VTOL VR state plus the flight-scene manager's
exit event. The installed game assemblies are from VTOL VR 1.13.4.

On 2026-11-07, VTOL VR v1.13.4m1 loaded the local 0.5.2-beta.1 DLL with the
Workshop recorder disabled. VTOLAPI threw a `GetVehicleEnum()` exception during
startup. Target Practice still produced a finalized 1617.373-second ACMI with
24,167 monotonic frames, 201 objects, valid object references and a verified
terrain cache. The recorder logged no warnings or errors.

At release, **201 Core tests and 45 lifecycle tests passed in both Debug
and Release (246 per configuration)**. Both net472 mod builds had zero warnings
and errors. Run both projects to include the mission startup tests.

```powershell
dotnet test tests\VTOLVRTacviewSPRecorder.Core.Tests\VTOLVRTacviewSPRecorder.Core.Tests.csproj -c Release
dotnet test tests\VTOLVRTacviewSPRecorder.Lifecycle.Tests\VTOLVRTacviewSPRecorder.Lifecycle.Tests.csproj -c Release
dotnet build VTOLVRTacviewSPRecorder.csproj -c Release -p:DeployMod=false
.\tools\PrepareBeta.ps1
```

The lifecycle suite compiles the actual `RecorderLifecycle.cs` with small native
runtime and session doubles. It exercises the coroutine and event handlers, not
a second implementation of the lifecycle. The doubles do not simulate Unity's
full engine, destroyed-object semantics, real terrain, or ACMI finalization.
Those boundaries still need gameplay checks; the existing Core suite separately
covers the real file writer and finalization rules.

Coverage includes the three supported mission scenes; mid-mission mod load;
missing map/scenario/actor readiness; late readiness after 30 seconds; duplicate
subscription suppression; native exit before destruction; instant restart with
new scenario identity between polls; map replacement; scene-exit polling fallback;
multiplayer suppression and transitions; bounded terrain discovery; cache cleanup;
transient check exceptions and throttled diagnostics; delayed/bounded session-start
retries; writer-fault retention; native manager replacement; and idempotent unload.

### Remaining gameplay coverage

Use the local candidate with only one enabled recorder copy. For a clean-install
check, disable VTOLAPI only when no other enabled mod requires it. Do not remove
another mod's dependency as part of testing this recorder.

- [x] Target Practice / generated map: ownship, AI, weapons, countermeasures,
  and terrain recorded and the ACMI finalized.
- [ ] Check 0.5.2-beta.1 playback visually in Tacview 1.9.5.
- [ ] Instant restart and quickload: each mission instance gets a separate file;
  the previous file is finalized once, with no recording reopened during exit.
- [ ] Slow loading: the readiness diagnostic is useful and recording starts when ready.
- [ ] Early exit during terrain discovery/export: no late start; MapId finalization
  remains safe; recoverable temporary files are retained only on a real fault.
- [ ] Multiplayer: no session or output is created, including while joining or leaving.
- [ ] Unload/reload: handlers are removed and a fresh mod load can attach again.

Expected first log: `Recorder lifecycle is monitoring native VTOL mission state
(VTOLAPI is not required).` Readiness warnings continue monitoring; initialization
failures retry at five-second intervals, up to three times per mission. A native
mission-state exception stops an active session while scope is unknown, logs with
a ten-second throttle, and retries monitoring. A writer fault waits for a new mission.

## Additional historical evidence — 2026-09-26

Reviewed locally on 2026-10-31: the previous Player.log identifies VTOL VR
v1.13.4m1 and four Target Practice sessions using 0.5.1-beta.1. All four have
matching finalized ACMI files, monotonic frame timestamps, an active e_coastbay
MapId, and no matching `.acmi.tmp`. Their durations are 705.386, 293.531, 796.942,
and 1772.646 seconds. Filenames use UTC 2026-09-25; the local session date is
2026-09-26 (Europe/Berlin).

The log contains 36 unavailable-entity sample warnings (25 ground, 6 sea,
4 aircraft, 1 missile) and no recorder error entries. These are historical
startup/finalization results with VTOLAPI working, not a fresh candidate flight,
a warning-free run, or a new Tacview visual check. They show that issue #1 is
not a universal failure of the recorder on game version 1.13.4.

## 0.5.1-beta.1 aircraft-label test

The DLL embeds the six flyable-aircraft definitions and installs them from
`Main.Awake`. Installer tests cover first install, unchanged-file detection,
replacement, preservation of unrelated files, failure cleanup, and catalog parity.
The definitions themselves were verified in Tacview 1.9.5.201 against both
original EF-24G reporter recordings; the short and long labels are correct.

Local candidate checks before release preparation on 2026-09-13: 201/201 Release tests passed; the net472
Release build had no warnings or errors. The built DLL's embedded-resource
installer passed first-install/current/update checks under Windows .NET CLR 4,
and its installed XML matched the source. Private-package, DLL-only Workshop
staging, and local Mod Loader DLL hashes matched. These checks preceded publication.

Fresh gameplay and mod-load integration remain community testing targets.
The maintainer does not own the EF-24G DLC and approved this community beta
without claiming a fresh EF-24G flight. Testers should:

1. Start VTOL VR with this candidate as the only enabled copy of the recorder.
2. Check the game log for `Tacview aircraft labels are current` or
   `Tacview aircraft labels installed/updated` and no new recorder errors.
3. To exercise first installation, with the game closed move the recorder-owned
   `Tacview.VTOLVR.PlayerAircraft.xml` out of the Tacview database directory into
   a backup folder, then load the mod again. Do not move other custom definitions.
4. Fly and finish an EF-24G single-player mission. Restart Tacview, then open
   the resulting ACMI: expect EF-24G/Mischief labels and the F-14 model.
5. Report the mod/Tacview versions, log result, aircraft labels and model;
   sanitize any shared recordings or logs first.

Release checks on 2026-09-13: 201/201 tests passed in both Debug and Release,
with 0 warnings/errors in both builds. GitHub ZIP and subscribed Workshop DLL
were downloaded and verified against the release build; see RELEASE_CHECKLIST.md.

## Verified on 2026-09-09

Target Practice, F/A-26B, VTOL VR v1.12.6m1, candidate 0.5.0-private-test.6:
1227.183 seconds, 234 objects, 120 gun samples, 51 chaff, 17 flares,
8 missiles, 6 bombs, 12 aircraft, 13 ground vehicles and 3 ships.
All non-static objects have one delete; all recorded parents resolve.
Timestamps are monotonic. No matching temporary file remained and the
recorder logged no warnings/errors. Terrain e_coastbay was installed and
its MapId activated. The tester reported working playback.

The 0.5.0-beta.1 release changed metadata only relative to that candidate.
This does not establish every mission, cannon family, or edge case below.
Akutan, early-exit and multiplayer tests remain open coverage targets.

## Prerequisites

Enable the candidate recorder; VTOLAPI is not required by 0.5.2. The published
0.5.1-beta.1 still needs VTOLAPI. Use Tacview 1.9.5 or newer with Advanced Options
and Auto Terrain Switch enabled. Restart Tacview after new terrain is generated.

## Expected evidence

Tagged runtime lines are in:

```text
%USERPROFILE%\AppData\LocalLow\Boundless Dynamics, LLC\VTOLVR\Player.log
```

Expected categories include `Aircraft`, `Ground`, `Sea`, `Missile`, `Bomb`, `Rocket`, `Flare`, and `Chaff` registration/removal plus one session start and stop. IDs and names are mission-dependent. The first ownship is `100`; every later object ID is session-unique. Reuse of one pooled `CMFlare` must still allocate a new ID. A team swap should not generate a false removal because Actor unregisters have a 250 ms grace. Repeating sample failures or capture-cap messages more often than the documented throttle are defects.

At session startup, expect:

```text
Countermeasure capture readiness: flare=True, advanced-chaff=True (typed event), particle-chaff=True.
```

Terrain source discovery and mesh preflight complete before the ACMI header is
created; the file/cache job then starts independently after recording is
active. First expect one source line. Quick Flight/custom generated maps should
name the `VTMapGenerator gameplay heightfield`; an Akutan Campaign map with an
unambiguous selected terrain surface should name the
`verified Akutan multi-resolution MeshCollider heightfield` rather than
failing because `VTMapGenerator` has no `hmBdt`:

In the unreleased build, measure `mainThreadSnapshotMs` and `workerMs`
separately on a cache miss. The snapshot still runs on Unity's main thread.
Indexing and 508 × 508 topology resolution run in the background. On a cache
hit, check that the worker build is skipped.

```text
Tacview terrain source prepared: <source> (<width>x<height>, MapId 'VTOLVR.<map>.<fingerprint>').
```

On a first visit to a terrain fingerprint, then expect one completion line
similar to:

```text
Tacview terrain installed: VTOLVR.<map>.<fingerprint> (<width>x<height>) at '<user XML path>'. Restart Tacview before opening this recording.
```

On later visits to the exact same terrain, expect:

```text
Tacview terrain cache is current: VTOLVR.<map>.<fingerprint>
```

One `Tacview terrain companion is unavailable` or `Tacview terrain export
failed` warning is a terrain defect to preserve, but it must not stop or fault
the ACMI recorder. For Akutan, preserve the exact discovery error: an
unreadable mesh, a mixed/nested LOD, an overlap, or a gap must remain
unsupported instead of receiving a guessed `MapId`. The old Akutan message
about unavailable `VTMapGenerator` height data alone is a regression when the
verified MeshCollider source is selected.
If the mission ends before a first-time export completes, expect a warning that
terrain was not ready and a finalized ACMI containing a commented `//MapId=...`
reservation rather than an active `0,MapId=...`.

The first advanced-radar chaff release must then produce exactly one session
line confirming that the typed event reached the recorder:

```text
Countermeasure advanced chaff typed-event capture received its first release.
```

There must be no Harmony attempt or `ILGeneration` exception for
`AdvRdrChaff()`.

## Suggested 5–10 minute mission

Choose a singleplayer mission containing allied/enemy aircraft, at least one Ground or Sea unit, and weapons usable by the player or AI.

1. At the main menu, confirm the mod loads but no recording session starts.
2. Enter the mission and wait for ownship, other aircraft, and available Ground/Sea registrations. On the first visit to this map version, also wait for the terrain-installed log line before leaving the mission.
3. Fly straight, bank both ways, turn roughly 360 degrees, climb, and descend to recheck the established nine-field Aircraft transform.
4. Fire one guided missile, one bomb, and one unguided rocket where the loadout permits. Note approximate times and intended targets. Let AI fire at least one weapon if practical.
5. Fire the normal aircraft gun for several short bursts. In the ACMI, confirm
   visible `Projectile+Bullet` samples have a real `Parent`, `Coalition`, and
   `Color`, follow the actual Bullet position between updates, and end with an
   eventless Delete after the real `KillBullet`/pool teardown. Capture remains
   bounded at 10 accepted samples per emitter per second, 60 globally, and 32
   active. It is not an accounting of every physical round and does not invent
   a hit event. If an aircraft uses `VTOLCannon`, test that weapon as well.
6. Release one flare, then a rapid flare salvo, then enough later flares to exercise a pooled GameObject generation. Each release must have a fresh Tacview ID, a real moving transform, and a final sample before Delete.
7. Release chaff. If both radar modes are practically selectable, test each: advanced chaff must follow its real 16-slot simulation state; non-advanced chaff must start at the real launcher/particle-burst position and end by particle liveness or the safety TTL. No owner-position substitute is acceptable.
8. Observe a real miss/timeout and a detonation if the mission permits. Do not infer a hit solely from an explosion; compare emitted events with actual game evidence. Countermeasure use must not create a guessed “decoy successful” relation or event.
9. Move near or observe a Ground/Sea unit. A stationary unit should keep its trail/state without repeated blank transform lines; a moving unit should update at roughly 2 Hz.
10. If safe, trigger one actor death and one non-death despawn/pooling case. Death must receive exactly one `Destroyed`/delete sequence; generic despawn/pooling must preserve history and receive a delete without a fabricated `LeftArea` event.
11. End the mission while at least one flare or chaff is active. Confirm the final drain preserves Spawn/final/Delete ordering, then confirm a finalized `.acmi` and no matching `.tmp`.

## Raw ACMI checks before Tacview

Runtime files are expected under:

```text
%USERPROFILE%\Documents\Tacview\VTOL VR\
```

Check the text file for:

- `FileVersion=2.2`, `Theater`, `Category=Singleplayer`, one sanitized
  active `0,MapId=VTOLVR.<map>.<16 lowercase hex characters>` only when the
  matching terrain files were confirmed, and plausible briefing/title fields;
- after an intentionally very short mission or a terrain export failure, no
  active `0,MapId` and exactly one `//MapId=VTOLVR.<map>.<fingerprint>` comment;
- no `ReferenceLongitude` or `ReferenceLatitude`;
- transform order `Longitude|Latitude|Altitude|Roll|Pitch|Yaw|U|V|Heading`;
- `Air`, `Weapon+Missile`, `Weapon+Bomb`, `Weapon+Rocket`, `Ground+Vehicle`, and `Sea+Watercraft` tags only where corresponding real objects existed;
- `Misc+Decoy+Flare` and `Misc+Decoy+Chaff`, `Name=Flare`/`Name=Chaff`, and a valid aircraft `Parent` where ownership was resolved;
- each known VTOL VR aircraft keeps its fictional `Name` and receives only the reviewed exact-match `Shape`; Campaign runtime aliases `FA-26B` and `MANTA` must receive the same reviewed Shape as `F/A-26B` and `Manta UCAV`; unknown/modded aircraft receive no invented Shape;
- the six configured Ground families receive only their exact reviewed Shapes; unknown Ground actors and airbases receive no invented Shape;
- stock Carrier and Escort Cruiser groups receive their reviewed Tacview ship proxies (`Watercraft.CVN-68.obj` and `Watercraft.CG-47.obj`) while retaining the VTOL VR Name. A custom/unknown carrier or decorated vessel without a confirmed canonical prefab name must stay generic rather than inheriting a stock ship Shape;
- sampled gun bullets use `Type=Projectile+Bullet`, real `Parent`, coalition and color, then eventless Delete at the real Bullet lifecycle boundary. They must contain no invented `Event=Fired`, `Event=Hit`, `Destroyed`, or `Timeout` marker and must not be interpreted as one object per physical round;
- `Parent=<HEX>` links to the real launcher and `LockedTarget=<HEX>` only when a registered real target was available at launch;
- no invented `Launcher=`, generic `Target=`, `Event=Fired`, or `Event=Hit` fields;
- `Destroyed` or documented `Timeout|SourceId:...` only where explicit game state supports them; generic disappearance must use an eventless delete, not an inferred `LeftArea`;
- each object deleted once and no later reuse of its ID;
- every `Parent`, `LockedTarget`, `Next`, `SourceId`, and `TargetId` resolves to an object created in the same or an earlier ACMI frame;
- no frames containing only redundant `T=||||||||` lines for stationary Ground/Sea objects;
- no countermeasure ID reused after Delete, including when a `CMFlare` GameObject is pooled and reactivated.

## Terrain companion checks before Tacview

The only managed terrain root is:

```text
%APPDATA%\Tacview\Data\Terrain\Custom\
```

For a recording with a completed/verified terrain export:

1. Copy the exact active `0,MapId` value from the finalized ACMI header. A
   commented `//MapId` means this recording deliberately has no selectable
   terrain companion and the remaining matching-file checks do not apply.
2. Confirm files named `<MapId>.raw`, `<MapId>.xml`, and `<MapId>.sha256`
   exist directly in that directory. No file is allowed under Tacview's
   `Program Files` tree.
3. Confirm the XML `CustomHeightmap Id` (lowercase `d`, not uppercase `ID`)
   exactly equals the ACMI `MapId`, its
   `<File>` exactly names `<MapId>.raw`, and it contains `Visible=false`,
   `BigEndian=0`, `Signed=true`, `AltitudeFactor=1`, `AltitudeOffset=0`, and
   `Projection=Quad`.
4. Confirm RAW length equals `Width * Height * 2`, both dimensions are between
   2 and 1025, and the SHA-256 of the RAW equals the lowercase value in the
   `.sha256` sidecar.
5. Confirm the four XML corners are finite WGS-84 coordinates ordered
   BottomLeft, BottomRight, TopRight, TopLeft. Longitude must increase along
   VTOL global +X/east and latitude along VTOL global +Z/north, using the same
   GPS convention as recorded objects.
6. Re-enter the unchanged map: the `MapId` must remain identical, the cache
   must report current, and the three files must not be rewritten.
7. For a controlled copy of a custom map, change meaningful terrain while
   retaining its `mapID`: the fingerprint suffix should change and a new three
   file set should be created without deleting the old one.
8. Place a harmless foreign `CustomHeightmapList.xml` or differently prefixed
   test file in the directory before the run. Its bytes and timestamp must
   remain unchanged. Remove only the harmless test file afterward.
9. End a first visit before the installed log appears: the finalized ACMI must
   contain only `//MapId=...`, not active `0,MapId=...`. A suppression or ACMI
   move failure must leave `.acmi.tmp` and must not publish a final `.acmi`.
10. **Quick Flight regression:** reproduce the previously visually present
    terrain on a fresh recording. Confirm Tacview no longer creates an unnamed
    `Heightmap#` entry, Auto Terrain Switch selects the XML's exact `Id`, and
    an asymmetric ridge remains in the correct map quadrant.
11. **Akutan Campaign regression:** run Island Defense or Darkness on
    `map_akutan`. Confirm the recorder prepares the
    `verified Akutan multi-resolution MeshCollider heightfield`, emits/uses an
    active `MapId` only after mesh preflight and export verification, and does
    not report only the old missing-`hmBdt` message. Compare one coastal
    mountain/ridge and the mountain between the player and the enemy ships
    between VTOL and Tacview. If the selected runtime mesh LOD is ambiguous or
    incomplete or any uncovered four-neighbour component is enclosed, retain
    the warning and ensure the finalized file has no active `MapId`. Confirm
    boundary-connected ocean is 0 m MSL, and record the synchronous pre-header
    startup pause. This path is not yet live-validated by this document.

The raster is explicitly emitted west-to-east by column and north-to-south by
row, in signed little-endian whole meters MSL. The Akutan source derives each
snapshot vertex from the actual runtime Transform and VTOL world/global/GPS
converters; there are no old Akutan constants, guessed altitude factor,
`fallbackHeightmap` decoder, Physics raycast grid, or Floating Origin offset
baked into the export.

## Tacview check

Close and restart Tacview after a newly generated XML. In `Add-ons ->
Enable/Disable Add-ons`, confirm **Advanced Options** is enabled; in `Add-ons ->
Advanced Options`, confirm **Auto Terrain Switch** is checked. Open the
finalized `.acmi`, never a `.tmp`, and verify:

- no format warning and a duration matching the mission;
- Aircraft retain correct direction, bank, altitude, and curved trails;
- missiles/rockets/bombs originate from the correct parent object and follow plausible trajectories;
- reviewed aircraft Shapes display plausible proxy models while the object list retains the fictional VTOL VR names;
- Campaign `FA-26B` and `MANTA` AI aircraft display their same reviewed proxies as `F/A-26B` and `Manta UCAV`; this is an exact alias check, not a fuzzy-name resolver;
- Artillery, MBT2-E, MAD-4 Launcher, MAD-4 Radar, IR APC, and SAM Radar display their documented visual proxies while retaining their VTOL VR names;
- flares and chaff are visible, parented to the correct aircraft when known, and end at plausible times without displacing missile tracks;
- Ground/Sea objects have plausible location, heading, coalition, color, and lifecycle;
- stock Carrier/Escort Cruiser ship proxies are visible but clearly treated as visual approximations; other/custom ships may remain generic blocks;
- gun samples follow real pooled Bullet lifecycles to their teardown endpoint.
  Do not use their count or endpoint to claim an exact fired-round count or a hit;
- Allied/Enemy bullseyes and non-carrier airbases appear once without duplicated carrier objects;
- object trails remain after deletion while active state ends at the correct time;
- the selected elevation-map ID exactly matches the ACMI `MapId`, while a
  recording from another fingerprint switches to its own matching ID;
- a distinctive mountain/ridge is in the same north/east map quadrant as in
  VTOL VR, proving the RAW is neither vertically flipped nor rotated; compare
  at least one asymmetric feature near a corner and one near the center;
- aircraft and ground units that are on/near the surface sit plausibly on the
  relief, coastline and sea level align with their recorded positions, and a
  climb through a valley shows the expected relative ridge heights;
- Tacview shows true 3D height relief but no VTOL VR ground texture, buildings,
  bridges, caves, overhangs, or scenery meshes. Those are intentionally out of
  scope;
- playback remains responsive in the populated segment.

## Failure evidence

Before retrying, preserve:

- complete `Player.log`;
- all matching `.acmi` and `.acmi.tmp` files;
- the three matching `VTOLVR.<map>.<fingerprint>.*` terrain files (do not
  publish or redistribute the RAW); directory listing and hashes are usually
  sufficient for a report;
- the deployed `item.json` and DLL plus DLL SHA-256 (PDB only for local debug builds);
- approximate UTC event times, mission/map, aircraft/loadout, weapon type, intended target, and observed result;
- Tacview screenshots of the object list and affected timeline.

Keep `.tmp` files. A writer/finalization fault intentionally retains them and must not be logged as a successful output.

## Safe removal

With VTOL VR and the Mod Loader closed, remove exactly the one approved local-mod folder shown above. Do not remove the parent `Mods` folder, VTOLAPI, Workshop content, baseline archive, or recorded ACMI files.

With Tacview closed, terrain can be removed separately by deleting only files
whose names begin with `VTOLVR.` from:

```text
%APPDATA%\Tacview\Data\Terrain\Custom\
```

Never delete the parent `Custom` folder, `CustomHeightmapList.xml`, or other
simulators'/users' XML, RAW, checksum, or texture files. Generated terrain is a
local interoperability cache derived from the user's installed game; it is not
part of the mod package and must not be redistributed with a release.
