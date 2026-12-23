# Tacview Singleplayer Recorder 0.7.0-beta.1

**Community beta · 23 December 2026**

See where your radar was pointing, who had a lock on you and where
your jammers were aimed. The recorder saves this data automatically
during supported single-player flights. The optional **VTOL VR Sensors**
add-on draws it in Tacview's 3D view.

## Try it without flying a mission

1. Close Tacview. Download [VTOL-VR-Sensors-0.7.0-beta.1.zip](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Sensors-0.7.0-beta.1.zip).
   Extract the folder inside the ZIP to `%APPDATA%\Tacview\AddOns\`.
   The result should be `%APPDATA%\Tacview\AddOns\VTOL-VR-Sensors\main.lua`.
2. In Tacview 1.9.5 or later, enable **VTOL VR Sensors** under
   **Add-ons → Enable/Disable Add-ons**. Restart if needed.
3. Open [VTOL-VR-Radar-and-EW.acmi](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Radar-and-EW.acmi).
   Select the blue EF-24G, zoom out and scrub through this fictional flight.

| Time | What to look for |
| --- | --- |
| 6 s | Cyan radar sweep and pink NOISE beam toward the ship |
| 12 s | Simultaneous NOISE and purple DRFM beams with an amber lock on the F/A-26B |
| 23 s | Green SAS beam from the ship, an incoming lock and a JAM RX indication |
| 37 s | All beams and locks off. Rewind to 11 s to see them return. |

Use **Add-ons → VTOL VR Sensors** to toggle other radars, locks, EW and
the status display. Select a transmitting platform to see its program,
band, power setting and known aim reference.

## Update the recorder

- **Steam Workshop** users get the game mod through the [existing item](https://steamcommunity.com/sharedfiles/filedetails/?id=3798566504).
  Wait for Steam to finish, click **Refresh** in VTOL VR Mod Loader,
  enable **Load on Start** and click **Play**. Download the Tacview
  add-on separately if you want the 3D overlay.
- **Manual install** users can download [Tacview-Singleplayer-Recorder-0.7.0-beta.1.zip](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/Tacview-Singleplayer-Recorder-0.7.0-beta.1.zip).
  Close the game and loader, then extract the included folder into the
  game's `@Mod Loader\Mods\` directory. Keep only one recorder enabled.
- **After flying**, leave the mission normally. Open the newest `.acmi`
  in `Documents\Tacview\VTOL VR`. The event log includes EW program
  changes, your lock changes and radar interference indications.

The [offline flight viewer](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/FlightReview.html)
still provides instrument charts and CSV export. The
[training circuit](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.7.0-beta.1/VTOL-VR-Training-Circuit.acmi)
is a separate example for takeoffs and landings. `SHA256SUMS.txt` covers
the five downloads and the extracted recorder DLL.

## Reading the display

- Radar length shows the configured scan limit. The amber line requires
  a confirmed lock on a live recorded object. Search contacts and false
  targets do not create lock lines.
- **EW guides have a fixed 10 km length.** They illustrate direction and
  angular spread. A beam alone cannot establish effective range or prove
  that a target was jammed. **JAM RX** comes from the receiving radar.
- The recorder samples available sensors five times per second. It keeps
  one search set, one confirmed lock and up to eight active transmitters
  per platform. Short pulses can be missed. Older files lack these samples.

## Testing and feedback

This single-player beta passed automated tests. Tacview 1.9.5 loaded and
re-saved the example, and the Lua checks verified the submitted geometry
at all 201 timestamps. A fresh VR mission, cockpit comparison, visual
check and headset performance measurements remain open. Multiplayer and
co-op are skipped.

See the [first-flight guide](https://github.com/kerimala/vtolvr-tacview-recorder#how-to-record-your-first-flight)
and [sensor details](https://github.com/kerimala/vtolvr-tacview-recorder/blob/main/docs/RADAR_AND_EW.md).
If something looks wrong, please include the aircraft, game and Tacview
versions, sensor mode and time in the recording in a
[bug report](https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=bug_report.yml).
Please remove personal information before sharing files.
