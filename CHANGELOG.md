# Changelog

This file records intended community-visible changes. It does not mean that a
version has been published.

## Community beta — 0.7.0-beta.1 (2026-12-23)

See the [release notes](docs/RELEASE_NOTES_0.7.0_BETA.md) for the sensor
add-on and example flight.

- Record available search beams and confirmed radar locks on player, AI,
  ground and sea platforms. Clear lost contacts and avoid assigning false
  radar returns to real aircraft.
- Preserve simultaneous NOISE, DRFM and SAS transmissions, their direction,
  band, power setting and explicit aim references. Report the player's
  radar interference indication separately.
- Add an optional [Tacview 3D overlay](tacview/VTOL-VR-Sensors/README.md)
  and a fictional 40-second example. EW guides illustrate direction and
  angular falloff. Their fixed length does not represent an effective range.

## Community beta — 0.6.0-beta.1 (2026-12-23)

### Added

- Player aircraft now record available airspeeds, angle of attack, vertical
  G, fuel volume and mass, ground contact, landing gear and arresting hook.
- Confirmed takeoffs and landings create Tacview events with the first
  measured airspeed, angle of attack and fuel at the transition.
- [Flight review](tools/FlightReview.html) opens existing recorder files
  offline. It includes a synchronized route, charts, playback, event
  navigation and metric CSV export.

### Fixed

- Writers now reserve a unique temporary file before writing. Simultaneous
  starts keep separate recordings and leave existing recovery files intact.
- A long mission name can end at an emoji without producing a broken filename.
  If Windows cannot resolve Documents, the recorder logs a startup failure
  instead of using a relative path under the game directory.
- A normal Unity quit now closes an active recording even if no mission
  exit or mod unload event arrives first. Forced termination can still leave
  a recoverable `.acmi.tmp` file.
- Repeated terrain probe exceptions now use the same 20-attempt limit as
  unavailable terrain. Recording still requires confirmed single-player state.
- A transient mission-state error no longer resets the delay or attempt limit
  after a failed start, or opens new files after a writer fault.
- Removed a periodic frame hitch in busy missions: the 5-second weapon and gun
  re-scan now only attaches new launchers and is spread over about a second of
  ticks instead of rebuilding every unit's subscriptions in one frame.
- Rocket impacts and missed missiles no longer appear as "destroyed" in the
  event log. A guided weapon that detonates on its tracked target keeps its
  Destroyed event; a miss with a known shooter keeps its Timeout "Miss" event.
- Missile `LockedTarget` now follows lock-after-launch shots and retargets,
  and infrared missiles (for example the AIRS-T) show the target their heat
  seeker is tracking.
- Finished missiles and pooled rockets can no longer reappear as short-lived
  ghost objects from the fired-list safety resync.
- Gun rounds outside the sampling budget are rejected before any work is done.
- Lower steady allocation churn: actor metadata is re-polled every 10 s instead
  of every 2 s (team/designation events still update it immediately), and the
  sampling loop no longer allocates a closure per tick.
- Event handlers on destroyed actors are released at removal.
- Fixed Akutan terrain discovery. The previous hierarchy check looked for
  the two parent objects in reverse order and rejected all 35 stock tiles.
- Akutan still needs a mesh snapshot on Unity's main thread. On a cache miss
  the recorder now builds the index and resolves the heightfield on a worker
  while the flight is being recorded. The provisional terrain ID becomes
  active only after the local files have been verified.
- Terrain MapIds no longer depend on the floating-origin offset (generated
  maps) or on map-file modification times. Existing terrain caches get a new ID
  once, so each map is exported one more time; old files remain for old
  recordings.
- Terrain installs tolerate a concurrent install of the same ID, clean up
  their own stale temporary files, skip sampling when the terrain folder is not
  writable, log when an export stops early, and no longer re-hash the RAW on
  the main thread after the worker verified it.

## Community beta — 0.5.2-beta.1 (2026-11-08)

- Fix mission startup when VTOLAPI fails to initialize or never emits its scene
  events ([issue #1](https://github.com/kerimala/vtolvr-tacview-recorder/issues/1)).
  Native mission-state polling starts recordings, and Unity scene changes plus
  native mission-exit events finalize them. Native map/scenario identity detects
  instant restarts even between polls.
- Remove the VTOLAPI assembly and Workshop-manifest dependency. Ownship discovery
  uses `FlightSceneManager.playerActor` with the existing actor-registry fallback.
- Keep monitoring slow loads, report missing readiness, recover from transient
  check failures, and bound failed session-start retries. Preserve the single-player
  scene allowlist, multiplayer suppression, and terrain discovery fallback.
- Add a separate lifecycle suite that compiles the production lifecycle with
  simulated native boundaries. Game assets and a running game are not required
  for these tests.
- Honor `VTOLVRPath` for all game assembly references when building outside the
  default Steam installation directory.
- Thanks to **gollth** for investigating the failure and proposing native-state
  monitoring in [PR #2](https://github.com/kerimala/vtolvr-tacview-recorder/pull/2).

Live validation covered Target Practice on VTOL VR v1.13.4m1. The recorder
finalized the flight despite a VTOLAPI initialization exception.

## Community beta — 0.5.1-beta.1 (2026-09-13)

- Embedded aircraft-label definitions in the recorder DLL, with automatic
  installation/update on mod load for the six flyable aircraft. This corrects
  EF-24G being labelled F-4 while retaining the existing model proxies.
- Only the recorder-owned XML in the current user's Tacview database directory
  is updated. Current files are left untouched; failed installs log a warning
  and recording continues. Restart Tacview after an installation or update.
- Existing recordings work without modification. Both GitHub/manual and
  Workshop distributions carry the definitions inside the same DLL.

- Validation: 201 automated tests; label definitions checked in Tacview 1.9.5.201
  using two existing EF-24G recordings. Fresh EF-24G gameplay and mod-load
  integration remain community testing targets.

## Community beta — 0.5.0-beta.1 (2026-09-09)

### Added

- Optional local Tacview 1.9.5 terrain companions with versioned `MapId`
  switching.
- Fail-closed Akutan MeshCollider terrain preparation with a resolved 508 ×
  508 heightfield lattice and boundary-connected sea-level handling.
- Reviewed exact Campaign aircraft aliases and stock Carrier/Escort Cruiser
  visual proxy mappings.
- Live `Projectile+Bullet` samples from real VTOL VR Bullet instances for M61
  and `VTOLCannon`/GAU-8 fire, with eventless lifecycle deletes.
- Owner-approved original Workshop Candidate D at
  `assets/workshop/thumbnail-512.png` plus repository legal/privacy notices.

### Changed

- Terrain XML writes Tacview's case-sensitive `Id` attribute correctly.
- A terrain map is activated in ACMI only after the matching local cache is
  verified; an interrupted/failed terrain export leaves the reservation as an
  ACMI comment instead.

### Known limitations

- Single-player only; multiplayer sessions are intentionally not recorded.
- Akutan Campaign terrain alignment, Auto Terrain Switch, and startup
  performance remain open beta validation targets.
- Aircraft and ship shapes are visual proxies. Gun bullets are sampled from the
  real pool, not a round-by-round record, and do not invent hit events.
- GitHub Issues are the primary feedback path; Reddit is for discovery and
  announcements. No public publication or automatic feedback upload is implied.
