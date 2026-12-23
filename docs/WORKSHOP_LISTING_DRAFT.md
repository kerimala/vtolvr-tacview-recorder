# Steam Workshop listing

Published publicly on 2026-09-09: [Tacview Singleplayer Recorder](https://steamcommunity.com/sharedfiles/filedetails/?id=3798566504).
The original release included the owner-provided Tacview screenshot and required VTOLAPI.
Workshop download hash and Mod Manager discovery were verified; a fresh Workshop
in-game smoke test remains an open beta validation target.

Updated to **0.5.1-beta.1** on 2026-09-13. Public description/change note and
subscribed Workshop DLL hash verified against the GitHub release.

**0.5.2-beta.1 update, 2026-11-08.** The recorder no longer requires VTOLAPI.
Keep the thumbnail, visibility, Client Side tag and empty Required Items list.

## Uploader fields

| Field | Release value |
| --- | --- |
| Title | `Tacview Singleplayer Recorder` |
| Upload folder | `artifacts\beta\0.6.0-beta.1\workshop-staging\VTOLVRTacviewSPRecorder` |
| Contents | Exactly `VTOLVRTacviewSPRecorder.dll`; no PDB, private `item.json`, game assembly, Tacview model, generated terrain, or recording. |
| DLL name | `VTOLVRTacviewSPRecorder.dll` |
| Allow Load On Start | `true` |
| Show On Main Menu | `true` |
| Tag | `Client Side` only. Do **not** select `Multiplayer Compatible` or `Host Enforced`. |
| Dependency | None for 0.6.0. |
| Thumbnail | **Owner-approved Candidate D.** Use `assets/workshop/thumbnail-512.png` (512 x 512 PNG, SHA-256 `9A09197C535BFD4E916F608181D2DB7178B395E2F4868A738940B946EB4152E2`). It is original and contains no Mod Loader, VTOL VR, Tacview, or Boundless Dynamics logo. |
| First visibility | `Hidden` (the uploader maps this to Steam private). |
| Beta visibility | `Public` community beta. |
| Public visibility | Published; anonymous page access verified. |

## Workshop description

The 2026-12-22 text update added the first-flight instructions and recording
location above the existing feature list. Both sections were visible to
signed-out visitors on the English and German storefronts. Steam retained the
existing item, content and preview IDs at that time. The 0.6.0 update below
keeps that guide and links the separate offline viewer.

```text
[h1]Tacview Singleplayer Recorder — 0.6.0-beta.1 Community Beta[/h1]

Records supported VTOL VR single-player missions as Tacview ACMI 2.2 files for post-flight review.

[h2]How to record your first flight[/h2]
[b]Recording is automatic in single-player.[/b] No record button, hotkey or replay conversion. You can leave Tacview closed while you fly.

[olist]
[*]Install [url=https://store.steampowered.com/app/3018410/VTOL_VR_Mod_Loader/]VTOL VR Mod Loader[/url] on the same drive as VTOL VR. Click [b]Subscribe[/b] on this page and wait for Steam to finish downloading.
[*]Open [b]VTOL VR Mod Loader[/b] in your Steam library. Click [b]Refresh[/b] and enable [b]Load on Start[/b] (rocket icon) next to [b]Tacview Singleplayer Recorder[/b].
[*]Click [b]Play[/b] in the Mod Loader. Fly a single-player mission such as [b]Target Practice[/b], then leave the mission normally to save the flight.
[*]Press [b]Win + R[/b], type [b]shell:Personal[/b] and press Enter. In Documents, open [b]Tacview → VTOL VR[/b].
[*]Start [url=https://www.tacview.net/download/latest/en/]Tacview 1.9.5 or newer[/url]. Choose [b]File → Open[/b], select the newest [b].acmi[/b] in that folder and press Play. The free Starter edition works for personal playback.
[/olist]

[h2]Where is my recording?[/h2]
[b]Documents\Tacview\VTOL VR[/b] (your Documents folder may be in OneDrive).
[list]
[*]An [b].acmi.tmp[/b] is normal during flight. Return to the menu before closing VTOL VR. If the file remains, keep it and check Player.log for recorder errors.
[*]No file? Launch through the Mod Loader with only one recorder copy enabled. Multiplayer and co-op are skipped. [url=https://github.com/kerimala/vtolvr-tacview-recorder#how-to-record-your-first-flight]See the full guide and troubleshooting tips[/url].
[*]Missing terrain or wrong aircraft labels? Restart Tacview after the first flight on a map and keep Auto Terrain Switch enabled.
[/list]

[h2]New in 0.6.0 · Review your flight[/h2]
[list]
[*]In Tacview, select a takeoff or touchdown event to review your indicated airspeed, angle of attack and remaining fuel at that moment.
[*]New recordings include available player IAS, TAS, angle of attack, vertical G, fuel, ground contact, landing gear and arresting hook status.
[*]For offline charts, [url=https://github.com/kerimala/vtolvr-tacview-recorder/releases/tag/v0.6.0-beta.1]download FlightReview.html from GitHub Releases[/url]. Open it in your browser and drop your completed [b].acmi[/b] onto the demo. You can follow the route, jump to events and save a CSV without uploading anything.
[*]Older recordings still show the route, altitude, pitch and bank. Extra instrument data requires a new flight with this version.
[/list]

[h2]Features[/h2]
[list]
[*]Aircraft, weapons, ground/sea units, mission context, flares, and chaff
[*]Local Tacview terrain companion with matching MapId switching
[*]Experimental Akutan terrain with corrected tile discovery and background processing
[*]Reviewed aircraft and stock Carrier/Escort Cruiser visual proxy shapes
[*]Automatic Tacview labels for all six flyable aircraft, including the EF-24G/F-4 label fix
[*]Sampled gun rounds and improved tracking for guided weapons
[/list]

[h2]Requirements[/h2]
[list]
[*]VTOL VR Mod Loader
[*]Tacview 1.9.5 or newer
[/list]

[h2]Important[/h2]
[list]
[*]Single-player only. Multiplayer sessions are intentionally not recorded.
[*]The recorder works without VTOLAPI. Other mods may still need it.
[*]Terrain is a locally generated heightfield. Updated map IDs trigger a one-time rebuild on each map.
[*]Aircraft and ship shapes are visual proxies.
[*]After updating, load the mod once and restart Tacview to activate aircraft labels. Existing recordings also benefit.
[*]This build passed offline checks. Cockpit comparisons, VR performance and playback on Akutan still need live testing.
[*]Gun tracks sample pooled rounds. They cannot provide an exact round count or hit log.
[*]After a newly generated terrain cache, restart Tacview before opening the finalized ACMI and keep Auto Terrain Switch enabled.
[/list]

[h2]Beta feedback[/h2]
Please use the [url=https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=bug_report.yml]bug report form[/url] or [url=https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=feature_request.yml]feature request form[/url]. Include the recorder, VTOL VR, Mod Loader, and Tacview versions; mission/map; reproduction or use case; and sanitized Player.log, finalized ACMI, and Tacview screenshot evidence where applicable. Read the [url=https://github.com/kerimala/vtolvr-tacview-recorder/blob/main/SUPPORT.md]support and privacy guide[/url] first. Do not attach generated terrain RAW/XML files, extracted game assets, keys, credentials, or recordings containing other players' data.
```

## Future updates

Update the existing Workshop item `3798566504` rather than creating a duplicate.
Stage only the reviewed Release DLL, compare the downloaded hash after uploading,
and check the remaining runtime targets in `RELEASE_CHECKLIST.md`.

See [LEGAL_AND_PRIVACY.md](../LEGAL_AND_PRIVACY.md) for the independent-project,
no-endorsement, asset, EULA, and privacy boundaries.
