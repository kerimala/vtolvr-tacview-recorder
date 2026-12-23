# Tacview Singleplayer Recorder 0.6.0-beta.1

**Community beta · 23 December 2026**

Review a takeoff or landing with the airspeed, angle of attack and fuel
you had at that moment. Open a previous recording in the optional offline
viewer to follow your route and inspect altitude, pitch and bank.

## Get started

- **Steam Workshop** updates the [existing recorder](https://steamcommunity.com/sharedfiles/filedetails/?id=3798566504).
  Wait for the download, refresh the Mod Loader and enable **Load on Start**.
  Click **Play** in the loader and fly a single-player mission. Leave the
  mission normally, then open the newest `.acmi` in `Documents\Tacview\VTOL VR`.
- **Manual install** uses `Tacview-Singleplayer-Recorder-0.6.0-beta.1.zip`.
  Close the game and loader, then extract the included folder into the
  game's `@Mod Loader\Mods` directory. Keep only one recorder enabled.
- **FlightReview.html** runs locally in a browser. Open the saved file,
  try the synthetic circuit, then drop your own completed `.acmi` onto the
  page. Click a chart to seek, jump to takeoff or touchdown, or choose
  **Save CSV** for metric data. The viewer makes no network requests.
- **VTOL-VR-Training-Circuit.acmi** contains the same fictional flight
  for playback in Tacview. **SHA256SUMS.txt** lists the download hashes
  and the DLL hash for checking the extracted mod.

All four files are in the [GitHub release](https://github.com/kerimala/vtolvr-tacview-recorder/releases/tag/v0.6.0-beta.1).

## What changed

- New player recordings include available indicated and true airspeed,
  angle of attack, vertical G, fuel mass and volume, ground contact, gear
  and hook position. Earlier files retain the data they originally recorded.
- A confirmed takeoff or landing adds an event with the readings from the
  first contact change. Brief wheel bounces are filtered. A mission that
  starts airborne has no automatic takeoff event.
- Corrected Akutan terrain tile discovery and moved terrain processing
  off the main thread after the initial mesh snapshot. Updated map IDs
  trigger a one-time rebuild. Existing caches remain available for old flights.
- Improved guided weapon tracking, missile outcomes and launcher discovery
  in busy missions. Fixed several recording startup, file naming and
  shutdown cases. A normal application quit can now finalize a recording.

## Beta limits

The recorder supports single-player missions with VTOL VR Mod Loader and
works without VTOLAPI. Multiplayer and co-op are skipped. Tacview 1.9.5
or newer is recommended for 3D playback. Restart Tacview after the first
flight on a new map and keep Auto Terrain Switch enabled.

This build has been tested offline. A fresh VR flight, cockpit comparisons,
headset performance and playback in Tacview are still pending. Aircraft
can expose different instrument sets. A forced exit can leave an `.acmi.tmp`
file. Keep that file for recovery.

See the [first-flight guide](https://github.com/kerimala/vtolvr-tacview-recorder#how-to-record-your-first-flight),
[telemetry details](https://github.com/kerimala/vtolvr-tacview-recorder/blob/main/docs/FLIGHT_TELEMETRY.md)
and [support guide](https://github.com/kerimala/vtolvr-tacview-recorder/blob/main/SUPPORT.md).
Please remove personal information before sharing logs or recordings.
