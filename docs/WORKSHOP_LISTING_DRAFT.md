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
| Upload folder | `artifacts\beta\0.5.2-beta.1\workshop-staging\VTOLVRTacviewSPRecorder` |
| Contents | Exactly `VTOLVRTacviewSPRecorder.dll`; no PDB, private `item.json`, game assembly, Tacview model, generated terrain, or recording. |
| DLL name | `VTOLVRTacviewSPRecorder.dll` |
| Allow Load On Start | `true` |
| Show On Main Menu | `true` |
| Tag | `Client Side` only. Do **not** select `Multiplayer Compatible` or `Host Enforced`. |
| Dependency | None for 0.5.2. |
| Thumbnail | **Owner-approved Candidate D.** Use `assets/workshop/thumbnail-512.png` (512 x 512 PNG, SHA-256 `9A09197C535BFD4E916F608181D2DB7178B395E2F4868A738940B946EB4152E2`). It is original and contains no Mod Loader, VTOL VR, Tacview, or Boundless Dynamics logo. |
| First visibility | `Hidden` (the uploader maps this to Steam private). |
| Beta visibility | `Public` community beta. |
| Public visibility | Published; anonymous page access verified. |

## Workshop description (text-only update for 0.5.2-beta.1)

```text
[h1]How to record your first flight[/h1]
[b]Recording is automatic in single-player.[/b] No record button, hotkey or replay conversion. You can leave Tacview closed while you fly.

[olist]
[*]Install [url=https://store.steampowered.com/app/3018410/VTOL_VR_Mod_Loader/]VTOL VR Mod Loader[/url] on the same drive as VTOL VR. Click [b]Subscribe[/b] on this page and wait for Steam to finish downloading.
[*]Open [b]VTOL VR Mod Loader[/b] in your Steam library. Click [b]Refresh[/b] and enable [b]Load on Start[/b] (rocket icon) next to [b]Tacview Singleplayer Recorder[/b].
[*]Click [b]Play in the Mod Loader[/b]. Fly a single-player mission such as [b]Target Practice[/b], then leave the mission normally to save the flight.
[*]Press [b]Win + R[/b], type [b]shell:Personal[/b] and press Enter. In Documents, open [b]Tacview → VTOL VR[/b].
[*]Start [url=https://www.tacview.net/download/latest/en/]Tacview 1.9.5 or newer[/url]. Choose [b]File → Open[/b], select the newest [b].acmi[/b] in that folder and press Play. The free Starter edition works for personal playback.
[/olist]

[h2]Where is my recording?[/h2]
[b]Documents\Tacview\VTOL VR[/b] (your Documents folder may be in OneDrive).
[list]
[*]An [b].acmi.tmp[/b] is normal during flight. Return to the menu before closing VTOL VR. If the file remains, keep it and check the [url=https://github.com/kerimala/vtolvr-tacview-recorder/blob/main/SUPPORT.md]support guide[/url].
[*]No file? Launch through the Mod Loader with only one recorder copy enabled. Multiplayer and co-op are skipped.
[*]Missing terrain or wrong aircraft labels? Restart Tacview after the first flight on a map and keep Auto Terrain Switch enabled.
[/list]

[h2]Tacview Singleplayer Recorder • 0.5.2-beta.1[/h2]
Records aircraft, weapons, ground and sea units, flares, chaff and sampled cannon fire. Terrain elevation is generated locally without game textures. Models are approximations, gun samples are partial and Akutan terrain is experimental.

This version works without VTOLAPI. Keep it enabled if other mods need it.

[h2]Beta feedback[/h2]
[url=https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=bug_report.yml]Report a bug[/url] or [url=https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=feature_request.yml]suggest a feature[/url]. Include versions and the mission name. Remove private details from logs and screenshots. Never share game assets, generated terrain files or other players' data.
```

## Future updates

Update the existing Workshop item `3798566504` rather than creating a duplicate.
Stage only the reviewed Release DLL, compare the downloaded hash after uploading,
and check the remaining runtime targets in `RELEASE_CHECKLIST.md`.

See [LEGAL_AND_PRIVACY.md](../LEGAL_AND_PRIVACY.md) for the independent-project,
no-endorsement, asset, EULA, and privacy boundaries.
