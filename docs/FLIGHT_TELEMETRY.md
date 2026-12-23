# Player instruments and flight review

These features are available in 0.6.0-beta.1. The
[community feedback thread](https://www.reddit.com/r/vtolvr/comments/1vltcf1/wip_would_anyone_use_a_modern_tacview_recorder/)
asked for more flight data for debriefing. The recorder now samples the
current player's aircraft in single-player missions. Recording still starts
automatically. No new key bindings, plugins or game settings are needed.

## Review a flight

In Tacview, follow your aircraft and look for takeoff and landing entries
in the event log. The message includes the available IAS in knots, angle of
attack in degrees and fuel mass in kilograms. Instrument displays depend
on the [Tacview edition](https://www.tacview.net/features/standard/).

To review a flight in a browser, download [FlightReview.html](https://github.com/kerimala/vtolvr-tacview-recorder/releases/download/v0.6.0-beta.1/FlightReview.html),
open the saved file and drop a completed `.acmi` onto it. Use the aircraft
selector after a respawn, drag across a chart, or focus the time slider
and press the arrow keys to step one recorded sample at a time. The
takeoff and touchdown buttons jump to the first recorded change in contact.

- The page reads this recorder's plain UTF-8 ACMI 2.2 files in chunks. It
  makes no network requests and retains no flight history after closing.
  Compressed recordings and files with over 500,000 player samples are
  outside the viewer's scope.
- The route uses the game's native U/V coordinates. For early six-field
  files, the viewer sketches the path using a local GPS projection and
  marks the approximate scale. The CSV keeps the absent U/V columns empty.
- **Save CSV** exports numeric samples from the selected flight in seconds,
  degrees, meters, m/s, g, kg and liters. The display unit selector changes
  the charts only. Pilot and mission names are excluded from the spreadsheet.
  Coordinates and flight data are still present. Review them before sharing.
- Each chart and CSV row uses the last recorded value of each property.
  A blank cell indicates no value has been recorded yet. Older files cannot
  supply missing instruments. The page shows altitude, pitch and bank for
  those recordings.

## Sources and units

The adapter checks the current `FlightSceneManager.playerActor` and matches
`playerVehicleMaster.actor` before reading equipment. It skips inactive or
dead actors and ejected players. The table follows the
[ACMI object properties](https://raia-software-inc.gitbook.io/tacview/technical-documentation/acmi-telemetry-file-format#object-properties).
All numeric readings must be finite.

| ACMI property | VTOL VR source | Accepted values and output |
|---|---|---|
| `IAS` | `FlightInfo.indicatedAirspeed` | Nonnegative m/s, rounded to 0.1 m/s |
| `TAS` | `FlightInfo.airspeed` | Nonnegative m/s, rounded to 0.1 m/s |
| `AOA` | `FlightInfo.aoa` | Signed −180° to 180° with positive TAS, rounded to 0.1° |
| `VerticalGForce` | `FlightInfo.playerGs` | Signed pilot-axis load in g, rounded to 0.01 g while pilot G updates are enabled and running |
| `FuelVolume` | `VehicleMaster.fuelTanks[0].totalFuel` | Nonnegative liters, rounded to 1 L, including attached tanks |
| `FuelWeight` | `totalFuel × FuelTank.fuelDensity × 1000` | Nonnegative kg, rounded to 1 kg using the unrounded volume and a positive density in metric tonnes/L |
| `OnGround` | `FlightInfo.isLanded` | 1 for ground contact, 0 for airborne, with an active wheel controller or suspension source |
| `LandingGear` | `FlightInfo.wheelsController.gearAnimator.state` | 1 extended or 0 retracted, omitted in transit |
| `Tailhook` | `VehicleMaster.tailhook.isDeployed` | 1 deployed or 0 stowed when present. This does not indicate a wire catch. |

Fuel requires one unambiguous active root with a positive capacity and
a total at least as large as internal fuel. Attached tanks can take total
fuel above the root capacity. The game already includes their contents.
Missing density suppresses mass only. A real zero is preserved.

The recorder reads the current instruments on a successful scheduled
player pose, up to 10 Hz. It appends only changed rounded properties to
that object's line. Refueling can produce a record while parked. No
instrument fields are added to individual AI, weapon or decoy snapshots.
Sensor loss omits the affected fields. ACMI delta playback can continue
to display the last reading until another arrives. The first valid reading
after an observed outage is written again.

All six player aircraft in the inspected VTOL VR 1.13.4 resources had one
root tank, a flight computer, a wheel controller and a gear animator.
Five had a tailhook. The AH-94 had none. Among 30 AI pilot roots with an
actor, 29 had flight information and 17 had a wheel controller. None had
the same vehicle master at the root. AI instruments are outside this build.
Third-party aircraft can supply a subset of the fields.

## Takeoff and landing

The raw contact flag changes immediately. The recorder first needs one
second of consistent observations. It then writes a
[`TakenOff` or `Landed` event](https://raia-software-inc.gitbook.io/tacview/technical-documentation/acmi-telemetry-file-format#events)
after 0.75 seconds airborne or 0.30 seconds on the ground, respectively.
The event time is the confirmation time. Its text uses the first sample
of the sustained change. A brief bounce can appear in the raw contact flag
without producing a second event.

A different player object, unknown contact or a gap longer than 0.5 seconds
starts a new baseline. A mission loaded in flight produces no initial
takeoff. A very short touch-and-go or an exit immediately after touchdown
can end before confirmation. The recorder does not infer a landing from
altitude or a crash from acceleration.

## Offline validation

From the repository root, generate a fictional 155-second training
circuit and an optional standalone viewer with the same flight embedded.

```powershell
dotnet run --project tools/SyntheticAcmi -c Release -- --flight artifacts/demo.acmi
dotnet run --project tools/SyntheticAcmi -c Release -- --review artifacts/FlightReview.html
node --test tests/FlightReview.test.cjs
```

- The circuit has 1,551 samples. Liftoff and touchdown at 15.0 and 135.0 s
  share the same position. The writer emits one event at 15.8 s and one at
  135.3 s. Both report 140 kt IAS and 7.5° AOA. Fuel is 2,920 kg at liftoff
  and 2,759 kg at touchdown. The sample contains no captured mission data.
- The installed game's `MeasurementManager.SpeedToKnot` and `LitersToLbs`
  methods provided reference values for nine speeds and seven volumes at
  0.00084 tonnes/L. The compiled .NET Framework Release writer matched the
  rounded results in all 63 combinations. Vertical G and angle of attack
  still need cockpit checks.
- A read-only import pass parsed 51 earlier recordings with 511,837 player
  samples. A headless Chromium check exercised the demo, both transform
  layouts, aircraft replacement, metric mode, seeking and CSV download offline.
- A separate .NET Framework 4.7.2 harness replayed 24,167 frame times and
  74,627 object updates from a 1,617-second Target Practice flight. It used
  synthetic instruments on 14,724 player poses, simplified metadata and a
  counting text writer. Eleven alternating runs after warm-up gave median
  times of 229 ms before and 249 ms with the adapter and new writer, about
  1.4 µs extra per player pose. The additional output was 661,361 bytes.
  This measures serialization and managed test doubles. Unity, disk I/O
  and headset frame times require a live test.

## Live validation

1. Enable one local build. Start a single-player mission on the runway.
   Record the cockpit speed units, fuel units and loadout. Compare idle and
   steady-flight readings, including signed AOA and a level 1 g segment.
2. Take off, cycle gear and hook where equipped, turn and land. Stay on
   the ground for a second. Check one event per transition and inspect
   speed, AOA and fuel on the first contact sample in the offline viewer.
3. Check refueling or tank jettison with external fuel. Try an AH-94 or
   an aircraft without a hook. Start another mission airborne. Check that
   neither missing equipment nor mission start produces a false event.
4. Compare frame times and ACMI size in matched missions. Exit normally,
   check the log and open the finalized file in Tacview. Verify timeline,
   instrument units, aircraft selection and event navigation.
