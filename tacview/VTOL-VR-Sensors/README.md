# VTOL VR Sensors for Tacview 1.9.5

This optional Lua add-on displays radar sweeps, target locks and electronic
warfare (EW) in Tacview's 3D view. It reads completed single-player flights
from **Tacview Singleplayer Recorder 0.7.0-beta.1** or later.

1. Close Tacview. Extract the `VTOL-VR-Sensors` folder into
   `%APPDATA%\Tacview\AddOns\`. Check that the file is at
   `%APPDATA%\Tacview\AddOns\VTOL-VR-Sensors\main.lua`.
2. Start Tacview. Under **Add-ons → Enable/Disable Add-ons**, enable
   **VTOL VR Sensors**. Restart Tacview if the menu does not appear.
3. Open `VTOL-VR-Radar-and-EW.acmi` or your new recording. Select the
   aircraft you want to follow. Zoom out several kilometers to see the cones.
4. Open **Add-ons → VTOL VR Sensors** to toggle sweeps, other radars, locks,
   EW and the status display independently.

| Cue | Meaning |
| --- | --- |
| Cyan | Selected platform's search beam at the configured scan range. A 360° radar shows a wireframe sphere. |
| Amber | Confirmed radar lock between two live recorded objects. |
| Pink | NOISE transmission. |
| Purple | DRFM transmission mode. The display does not resolve individual pulses. |
| Green | SAS transmission mode. |
| JAM RX | The selected search radar reports receiving interference. |

**EW guides are always drawn 10 km long.** They illustrate direction. Their
width follows the transmitter's directional gain. A line without a cone
means the direction was available but the aperture was missing. A name after
`>` indicates a known aim reference. It does not establish a successful jam.

## Try the included example flight

The separate 40-second recording is fictional. Select the blue EF-24G.
At **6 s** you should see a radar sweep and a pink beam toward the ship.
At **12 s** the aircraft banks, holds a radar lock on the other aircraft and
transmits in two directions. At **23 s** the ship transmits in SAS mode.
At **37 s** all beams and locks are off. Rewind to **11 s** to see both
transmitters again.

Older files have no sensor samples. The add-on leaves them alone. If two
sets of radar graphics overlap, disable **Show radar sweeps** or **Show radar
locks** in this add-on and keep the EW display enabled.

The add-on does not change recordings, load network data or control the
camera. To remove it, disable it, close Tacview and remove only its
`VTOL-VR-Sensors` folder. The game recorder works independently.
