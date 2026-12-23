# Support and feedback

## Where is my flight?

Follow the [first-flight guide](README.md#how-to-record-your-first-flight)
with **Target Practice**. Recording starts automatically in single-player.
Exit the mission normally, then press **Win + R** and enter `shell:Personal`.
Open **Tacview → VTOL VR** in the Documents folder that Windows shows you.
Sort by **Date modified** and open the newest `.acmi` in Tacview.

If the file is missing, open `Player.log` from the same game session before
launching VTOL VR again. You can paste this path into **Win + R** on Windows.

```text
%USERPROFILE%\AppData\LocalLow\Boundless Dynamics, LLC\VTOLVR\Player.log
```

| What you see | What to check |
| --- | --- |
| No `[VTOLVRTacviewSPRecorder]` lines | Let Steam finish downloading, refresh the Mod Loader, enable **Load on Start** for the recorder and click **Play** in the loader. |
| `Awake at` but no `Recorder session started` | Check that you loaded the intended copy. Disable any duplicate manual or Workshop copy. Use 0.5.2 or newer to avoid the old VTOLAPI startup issue. Try a single-player mission and look for readiness warnings or startup errors. |
| `Recorder session start ignored: multiplayer mission` | Multiplayer and co-op sessions are skipped. |
| `Recorder session started` or `Recorder session stopped` | The log shows the output path. Documents may be redirected to OneDrive. If you restarted the mission, check for a separate file for each attempt. |
| Only `.acmi.tmp` | This is the working file during flight. If it remains after returning to the menu, keep the original and look for `incomplete ACMI`, `session faulted` or `Failed to finalize`. Check free space and write access to Documents. |
| Flight plays but terrain or labels look wrong | Restart Tacview and reopen the recording. Check [terrain setup](README.md#tacview-setup). A warning about a missing `MapId` alone does not mean the flight was lost. |
| Flight review shows a demo | Drop the completed `.acmi` onto the [offline viewer](README.md#flight-review) or choose **Open ACMI**. |
| Missing speed, fuel or G readings | Check that 0.6.0 or newer recorded this flight. Older files retain their original data. Some aircraft provide only a subset of instruments. |

This project has no automatic feedback upload or telemetry channel. Redact
personal paths, including those in the recorder's own log messages.

## Which form to use

- Use the [bug report form](https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=bug_report.yml) for broken behavior, compatibility problems, installation/documentation problems, and missing or incorrect recording output.
- Use the [feature request form](https://github.com/kerimala/vtolvr-tacview-recorder/issues/new?template=feature_request.yml) for a new capability or workflow improvement.
- Search existing issues before opening a new one. Keep one problem or proposal per issue and include the exact recorder, VTOL VR, Mod Loader, and Tacview versions.

If you first reported a problem on Steam or Reddit, put the steps and sanitized
evidence in one GitHub issue so the discussion stays together.

## Evidence checklist

For a bug, the issue form asks for the mission/map, reproduction steps,
expected and actual behavior, and evidence from:

- the relevant recorder lines from [Player.log](#where-is-my-flight)
- the finalized single-player `.acmi` under `Documents\Tacview\VTOL VR`
- a Tacview screenshot or short recording showing the result

If a file was never created, say so in the evidence field. Attach only the
smallest relevant excerpt or file. Include an approximate
mission time when the behavior is visible only during a particular event.

## Privacy and redistribution rules

Before uploading anything, remove or redact Windows usernames, full local
paths, tokens, keys, credentials, chat, and unrelated personal information.

Never attach:

- generated `VTOLVR.*.raw` or matching terrain cache files from `%APPDATA%\Tacview\Data\Terrain\Custom\`;
- extracted VTOL VR game assemblies, models, textures, maps, or other game assets;
- recordings or screenshots containing other players' multiplayer data; or
- credentials, API keys, Steam session data, or private account information.

The recorder is single-player only. Multiplayer recording is intentionally
suppressed, so reports should describe a single-player mission unless they are
specifically documenting that suppression. See
[LEGAL_AND_PRIVACY.md](LEGAL_AND_PRIVACY.md) for the distribution and EULA
boundaries.

## Before reporting a known limitation

Please read the [beta release notes](docs/RELEASE_NOTES_0.6.0_BETA.md),
especially the notes about local heightfield terrain, visual proxy shapes,
sampled pooled gun bullets, Tacview restart/Auto Terrain Switch, and
single-player scope.

The older 0.5.1-beta.1 requires VTOLAPI. Version 0.5.2 removed that dependency.
Include the exact recorder version in reports. The previous Target Practice
smoke test used 0.5.2. Feedback from new flights with 0.6.0 is welcome.
