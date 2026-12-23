# Tacview Singleplayer Recorder

**Recording starts automatically** when your VTOL VR single-player mission is
ready. Leave the mission to save the flight, then open the newest `.acmi` in
Tacview. There is no record button. Tacview can stay closed while you fly.

**New in 0.7.0** · [Set up the optional radar and EW display](#radar-and-electronic-warfare)
or [try the example flight](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Radar-and-EW.acmi).

## How to record your first flight

1. Install [VTOL VR Mod Loader](https://store.steampowered.com/app/3018410/VTOL_VR_Mod_Loader/)
   on the [same drive as VTOL VR](https://vtolvr-mods.com/docs/getting-started/).
   Install [Tacview 1.9.5 or newer](https://www.tacview.net/download/latest/en/).
   [Tacview Starter](https://www.tacview.net/features/starter/en/) is free for
   personal use and supports playback.
2. [Subscribe to the recorder on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3798566504).
   Wait for the download, then open **VTOL VR Mod Loader** from your Steam library.
3. Click **Refresh**, find **Tacview Singleplayer Recorder** and enable
   **Load on Start** with the rocket icon. Click **Play** in the Mod Loader
   each time you want to record.
4. Fly a **single-player** mission such as **Target Practice**. Leave the
   mission normally and return to the menu. Multiplayer and co-op are skipped.
5. Press **Win + R**, enter `shell:Personal` and press **Enter** to open your
   Windows Documents folder. Open **Tacview → VTOL VR** and sort by **Date modified**.
6. In Tacview, choose **File → Open** and select the newest `.acmi` from that
   folder. Select your aircraft and press **Play**. The
   [Tacview walkthrough](https://raia-software-inc.gitbook.io/tacview/getting-started/opening-a-file)
   shows how to follow it with the camera.

**Save location** — `Documents\Tacview\VTOL VR`. Windows may put Documents
in OneDrive. The filename includes the UTC start time and mission name.

### Can't find a recording?

- **Only an `.acmi.tmp` file?** This is normal during flight. Leave the mission
  before closing the game. If the file remains, keep it and check the log.
- **No folder or file?** Check that one copy is enabled, start the game through
  the Mod Loader and try Target Practice. Version 0.5.2 and later work without VTOLAPI.
  Search [Player.log](SUPPORT.md#evidence-checklist) for `Recorder session started`
  to find the exact output path. Redact personal paths before sharing logs.
- **Wrong terrain or aircraft labels?** Restart Tacview after the first flight
  or a new map, then reopen the file. See [Tacview setup](#tacview-setup).

### Manual installation

Use this option if you don't use the Workshop copy. Close VTOL VR and the Mod
Loader. Download [Tacview-Singleplayer-Recorder-0.7.0-beta.1.zip](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/Tacview-Singleplayer-Recorder-0.7.0-beta.1.zip)
and extract its `VTOLVRTacviewSPRecorder` folder into the game's `@Mod Loader/Mods/`
directory. The folder should contain `VTOLVRTacviewSPRecorder.dll` and `item.json`.
Open the Mod Loader and continue from step 3. Keep only one copy enabled.

## Radar and electronic warfare

The recorder saves available radar sweeps, confirmed locks and active
jammer transmissions automatically on new single-player flights. To see
the colored cones and lock lines in Tacview, install **VTOL VR Sensors**
once. This optional add-on is a separate download for Workshop users too.

1. Close Tacview and download [VTOL-VR-Sensors-0.7.0-beta.1.zip](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Sensors-0.7.0-beta.1.zip).
2. Press **Win + R** and open `%APPDATA%\Tacview`. Create `AddOns` if
   needed. Extract the `VTOL-VR-Sensors` folder into it. You should have
   `%APPDATA%\Tacview\AddOns\VTOL-VR-Sensors\main.lua`.
3. In Tacview, enable **VTOL VR Sensors** under **Add-ons → Enable/Disable
   Add-ons**. Restart Tacview if the sensor menu is missing.
4. Open [the 40-second example](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Radar-and-EW.acmi).
   Select the blue EF-24G and zoom out. At **6 s** look for the cyan
   search beam. At **12 s** check the two jammer beams and amber lock.
   At **23 s** the ship transmits and the EF-24G reports **JAM RX**.

The 10 km EW guides show direction and angular spread. Their length
does not measure effective range. Older flights have no sensor samples.
See the [color key and controls](tacview/VTOL-VR-Sensors/README.md)
and [sensor details](docs/RADAR_AND_EW.md).

## Status

**[0.7.0-beta.1 community beta](https://github.com/kerimala/vtolvr-tacview-recorder/releases/tag/v0.7.0-beta.1)**
adds [radar and electronic warfare](#radar-and-electronic-warfare). The
recorder passed offline tests and the example flight was checked through
Tacview 1.9.5's Lua interface. A fresh VR flight, cockpit comparisons,
visual inspection and headset performance checks remain open. See the
[release notes](docs/RELEASE_NOTES_0.7.0_BETA.md).

With 0.5.2, Target Practice on VTOL VR v1.13.4m1 produced a finalized 26-minute, 57-second
recording on 2026-11-07 even though VTOLAPI threw during initialization.

A fresh Target Practice flight on VTOL VR v1.12.6m1 was checked on
2026-09-09: 20 minutes 27 seconds, 234 objects, 120 sampled gun bullets,
51 chaff releases and 17 flares. The local terrain cache was installed and
activated, the recording finalized, and the recorder logged no warnings or
errors. The tester reported that playback worked.

Four later Target Practice recordings on v1.13.4m1 from 2026-09-26 were reviewed
on 2026-10-31: all four finalized, have monotonic frame times, and have no matching
temporary file. The log includes unavailable-entity sample warnings. These are
historical 0.5.1 results, not a gameplay test of the new lifecycle.

Akutan terrain alignment/startup performance, the second cannon family,
early exit during terrain export, and multiplayer suppression still need
broader live coverage. These remain beta validation targets, not claims of
completed testing. See [TESTING.md](TESTING.md).

## Flight review

Version 0.6.0 adds indicated and true airspeed, angle of attack,
vertical G, fuel, ground contact, gear and hook status where available.
In Tacview, open the event log and select a takeoff or touchdown to review
your speed, angle of attack and remaining fuel. These instruments require
a new flight recorded with 0.6.0 or later.

For an offline review, [download FlightReview.html](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/FlightReview.html)
and open the saved file in your browser. The demo is a synthetic training
circuit. Drop your completed `.acmi` onto the page to replace it with your
own flight. Click a chart to seek, select an event to see the
first contact change, or use **Save CSV** for a metric spreadsheet export.
Older recordings still show the route, altitude and attitude. Everything
stays on your device. The page needs no installation or Tacview license.

See [flight telemetry](docs/FLIGHT_TELEMETRY.md) for units, limitations
and a reproducible synthetic flight.

## Recorded data

- Player and AI aircraft
- Available player instruments, fuel, ground contact, gear and hook status
- Confirmed player takeoffs and landings
- Radar scan direction and aperture, one confirmed radar lock per platform,
  jammer transmissions and radar interference indications (0.7.0 and later)
- Missiles, bombs, and rockets
- Ground and sea units
- Airbases, bullseyes, and mission information
- Flares and chaff
- Live `Projectile+Bullet` samples from real VTOL VR Bullet instances for observed gun emissions
- Tacview model hints for recognized VTOL VR aircraft, ground vehicles, and
  the reviewed Carrier/Escort Cruiser sea families
- A local Tacview 1.9.5 custom elevation map generated from VTOL VR's active
  gameplay height data

The model hints are visual approximations, including the ship proxies. Original
VTOL VR names remain unchanged. No Tacview or VTOL VR model files are included.

When the mod loads, it automatically installs or updates its bundled
[aircraft-label definitions](tacview/README.md) for all six flyable aircraft.
This fixes labels such as **F-4** for an EF-24G with the correct F-14 model.
Restart Tacview after the first installation or an update; existing recordings
also receive the corrected labels. No separate XML installation is needed.

## Local terrain companion

The recorder does not put terrain in the ACMI file. After VTOL VR reports
`scenarioReady`, it reads the active generated gameplay heightfield where one
exists. A secondary static path supports authoritative Unity
`Terrain`/`TerrainData` tiles. Akutan has neither of those game objects, so the
candidate instead accepts only its verified `Platoons/akutan2`
`multiRes_terrain.*` non-convex MeshColliders whose readable `akutan2Colored_*`
shared mesh is also the paired MeshFilter/renderer mesh. It snapshots selected
runtime mesh vertices on Unity's main thread, applies the real transforms, then
converts world positions through VTOL global/GPS helpers before interpolating a
pure heightfield index. The stock tiles have no `LODGroup`. A tile under an
unverified `LODGroup`, overlapping levels, vertical faces, foreign meshes, and ambiguous
surfaces fail closed. On the exact reviewed Akutan lattice only, each uncovered
four-neighbour component must touch an outer raster edge and is then emitted as
0 m MSL ocean; an enclosed uncovered component fails closed. Diagonal contact
alone is not boundary connectivity. It does not decode `fallbackHeightmap` or
use Physics raycasts. Source discovery has a short bounded retry before the
ACMI writer/header is created; an unsupported map records normally without
`MapId`.

Generated/static exports are capped at 1025 x 1025 samples. The bounded mesh
snapshot path is fixed at the independently reviewed 508 x 508 lattice. Only the
triangle snapshot runs on Unity's main thread before the ACMI header is written;
its `MapId` is derived from the verified mesh family and whole-metre extent, so
recording starts without waiting for the heightfield. If that terrain is not
already cached, the indexing and topology resolution run on a worker thread
while the mission records, and every emitted sample must resolve before the
terrain is installed; a failed or unfinished resolution leaves the provisional
`MapId` commented out, as for any other unfinished terrain. Export yields every
four rows, and Core file hashing/writes also run on a worker thread. Leftover
temporary terrain files from an interrupted install are removed after an hour,
and an unwritable terrain folder skips the export. If terrain export fails, the
ACMI recording continues.

Recorder-owned terrain files are installed only in the current user's folder:

```text
%APPDATA%\Tacview\Data\Terrain\Custom\
```

Each terrain version consists of three `VTOLVR.*` files: one signed 16-bit
little-endian `.raw`, one Tacview 1.9.5 `.xml`, and one `.sha256` integrity
sidecar. The recorder never edits `CustomHeightmapList.xml`, never writes to
`Program Files`, and never modifies files without the `VTOLVR.` prefix.

The ACMI header contains a matching value such as:

```text
0,MapId=VTOLVR.e-coastbay.0123456789abcdef
```

The value is provisional while the mission is running. It remains an active
`0,MapId=...` property in the finalized ACMI only after the matching RAW/XML
cache has been verified or installed. If the mission ends early or terrain
startup, sampling, or file I/O fails, finalization changes only that reserved
header prefix to the valid
[ACMI comment](https://raia-software-inc.gitbook.io/tacview/technical-documentation/acmi-telemetry-file-format#comments)
`//MapId=...`. Auto Terrain Switch then cannot select a missing elevation map.
If even that safety rewrite or the final atomic move fails, the recorder retains
the recoverable `.acmi.tmp` instead of publishing an inconsistent final file.

The suffix fingerprints the active terrain, its map settings, coordinates,
source-file names and sizes (not modification times), and a 65 x 65 sample grid.
Corner coordinates are computed independently of VTOL VR's floating origin, so
a generated map keeps the same ID regardless of spawn point. Mesh sources additionally
include their verified mesh identities, vertex/triangle metadata, transformed
bounds, and selected hierarchy keys. If a creator changes terrain while reusing
the same VTOL map ID, a new terrain ID is normally generated; old files are
retained so old recordings still resolve to their matching map.

### Tacview setup

1. Use Tacview 1.9.5 or newer.
2. In `Add-ons -> Enable/Disable Add-ons`, enable the bundled **Advanced
   Options** add-on.
3. In `Add-ons -> Advanced Options`, keep **Auto Terrain Switch** enabled. It
   reads the ACMI `MapId` and selects the elevation map whose XML `Id` has the
   exact same case-sensitive value.
4. Complete a fresh VTOL VR mission and wait for the recorder's `Tacview
   terrain installed` or `Tacview terrain cache is current` log line.
5. Start Tacview afterward. If Tacview was already open when a new XML was
   generated, close and restart it before opening the ACMI.
6. Keep Tacview's real terrain display enabled.

The companion supplies actual 3D height relief only. It intentionally does not
copy or generate VTOL VR ground imagery. Tacview therefore continues to use its
own colors/textures unless the user separately configures a lawful texture.
See [LEGAL_AND_PRIVACY.md](LEGAL_AND_PRIVACY.md) for the independent-project,
license, EULA, asset, and privacy boundaries.

## Build from source

Install the .NET 8 SDK to build from source. The project uses the default
Steam installation paths. If VTOL VR or the Mod Loader is installed elsewhere,
override the matching MSBuild properties.

```powershell
dotnet restore
dotnet test tests\VTOLVRTacviewSPRecorder.Core.Tests\VTOLVRTacviewSPRecorder.Core.Tests.csproj -c Release
dotnet test tests\VTOLVRTacviewSPRecorder.Lifecycle.Tests\VTOLVRTacviewSPRecorder.Lifecycle.Tests.csproj -c Release
dotnet build VTOLVRTacviewSPRecorder.csproj -c Release -p:DeployMod=false
dotnet msbuild VTOLVRTacviewSPRecorder.csproj -t:CreateTestPackage -p:Configuration=Release -p:DeployMod=false
```

The package is created under:

```text
artifacts\test-package\VTOLVRTacviewSPRecorder
```

`DeployMod=false` prevents the build from installing the mod automatically.

To prepare the versioned local beta ZIP, private test package, DLL-only Workshop
staging, and checksums after running both test suites:

```powershell
.\tools\PrepareBeta.ps1
```

The outputs are under `artifacts\beta\0.7.0-beta.1\`. The script checks the
manifest and DLL versions, validates the staging contents and builds the
viewer, two synthetic ACMIs and optional Tacview add-on separately from the
game mod. It runs locally.

For a future Workshop upload, a separate PDB-free staging folder can be built
without changing the local installation:

```powershell
dotnet msbuild VTOLVRTacviewSPRecorder.csproj -t:CreateWorkshopStaging -p:Configuration=Release -p:DeployMod=false
```

It contains only the reviewed Release DLL. The official uploader supplies the
Workshop title, description, thumbnail, visibility, and DLL metadata; do not
upload the private test `item.json` or PDB. See
[RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md) and
[docs/WORKSHOP_LISTING_DRAFT.md](docs/WORKSHOP_LISTING_DRAFT.md) before any
upload.

## Current limitations

- Multiplayer recording is not supported.
- Aircraft, ground, and ship models are visual proxies, not exact replicas.
- Terrain is a heightfield: no buildings, bridges, caves, overhangs, scenery
  meshes, or VTOL VR surface textures are exported.
- Elevation is quantized to whole meters and capped at 1025 x 1025 samples;
  water is represented at sea level rather than as detailed seabed geometry.
- A map change that preserves all sampled heights and source metadata could
  theoretically retain the same fingerprint, although the 65 x 65 grid plus
  file metadata makes that unlikely for a meaningful terrain edit.
- Gun bullets are sampled from the real VTOL VR `Bullet` pool (at most 10 per
  emitter/s, 60 globally, 32 active), not a record of every physical round.
  They follow the actual Bullet transform and end at the real
  `KillBullet`/pool boundary; the recorder never synthesizes Fired, Hit,
  Destroyed, or Timeout events.
- The static Unity-Terrain and Akutan MeshCollider Campaign paths are code- and
  unit-test-covered but not yet live-validated. Quick Flight terrain visual
  presence does not prove Campaign alignment, LOD selection, or Auto Terrain
  Switch behavior.
- VTOL VR or Mod Loader updates may require compatibility changes.

## Terrain data and removal

The manual mod package contains only the DLL and `item.json`; it contains no
exported RAW/XML terrain, VTOL VR map asset, or Tacview asset. The generated
heightfield is a local interoperability cache derived during the user's own
mission. Do not redistribute the generated `.raw` files or extracted/derived
game assets; users must comply with the
[VTOL VR EULA](https://store.steampowered.com/eula/667970_eula_0) and
[Tacview license](https://www.tacview.net/license/en/) terms.

To remove only this mod's Tacview terrain cache, close Tacview and delete only
files whose names begin with `VTOLVR.` from:

```text
%APPDATA%\Tacview\Data\Terrain\Custom\
```

Do not delete the `Custom` directory or any other user's/custom simulator XML,
RAW, texture, or heightmap files.

Technical notes and test instructions are available in [docs](docs/) and
[TESTING.md](TESTING.md).

The project is open source under the [MIT License](LICENSE) for its original
code and artwork. The owner-approved Candidate D is finalized at
[`assets/workshop/thumbnail-512.png`](assets/workshop/thumbnail-512.png);
only the approved artwork is included in the public repository.
The publication process and draft community materials are in
[RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md), [CHANGELOG.md](CHANGELOG.md),
[docs/RELEASE_NOTES_0.7.0_BETA.md](docs/RELEASE_NOTES_0.7.0_BETA.md),
and [docs/WORKSHOP_LISTING_DRAFT.md](docs/WORKSHOP_LISTING_DRAFT.md). Publication uses a clean initial Git history. No third-party endorsement is claimed.

Community feedback is triaged through the [GitHub issue
templates](https://github.com/kerimala/vtolvr-tacview-recorder/issues/new/choose).
Reddit is useful for discovery and announcements, but GitHub Issues remain the
canonical triage channel. There is no automatic upload or placeholder support
email. Read [SUPPORT.md](SUPPORT.md) and [LEGAL_AND_PRIVACY.md](LEGAL_AND_PRIVACY.md)
before attaching logs or recordings; they explain the required evidence and
privacy rules.
