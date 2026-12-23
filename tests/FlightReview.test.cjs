// Run with node --test tests/FlightReview.test.cjs. No packages or browser required.
const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const page = fs.readFileSync(path.join(__dirname, "../tools/FlightReview.html"), "utf8");
const parser = page.split('<script id="acmi">')[1].split("</script>")[0];
const { parseFlight, csv } = vm.runInNewContext(parser + "\n({parseFlight,csv})", { TextDecoder });
const header = "FileType=text/acmi/tacview\nFileVersion=2.2\n" +
  "0,DataRecorder=VTOL VR Tacview Singleplayer Recorder\n";
const pose = "T=7|51|80|0|5|30|100|200|30,Type=Air+FixedWing";
const read = text => parseFlight(new Blob([header, text]));

test("radar and EW changes do not create extra positions, pilots or landing events", async () => {
  const { tracks } = await read(
    "#0\n100," + pose + "\n2A1," + pose + "\n" +
    "#0.2\n100,RadarMode=1,RadarRange=16000,VTOLEW=1:0;NOISE:2:60:45:0:44.4:2A1\n" +
    "2A1,LockedTargetMode=1,LockedTarget=100,VTOLEW=1:1\n" +
    "0,Event=Message|100|EW NOISE Low\n#0.4\n100,RadarMode=0,VTOLEW=1:0\n" +
    "#0.6\n100,T=||100||||||\n");
  assert.equal(tracks.length, 1);
  assert.equal(tracks[0].points.length, 2);
  assert.equal(tracks[0].events.length, 0);
  assert.equal(tracks[0].points[1].altitude, 100);
  assert.doesNotMatch(csv(tracks[0]), /NOISE|Radar|VTOLEW/);
});

test("sparse updates retain previous readings, support zero and mark the first contact", async () => {
  const { tracks } = await read(
    "#0\n100," + pose + ",IAS=0,OnGround=1,FuelWeight=2900\n" +
    "#1\n100,FuelWeight=3000\n#15\n100,T=||81||||||,IAS=72,OnGround=0\n" +
    "#15.8\n100,IAS=74\n0,Event=TakenOff|100|Takeoff\n" +
    "#70\n100,OnGround=1,IAS=64\n#70.3\n0,Event=Landed|100|Touchdown\n");
  const [player] = tracks;
  assert.equal(player.points.length, 5);
  assert.equal(player.points[1].IAS, 0);
  assert.equal(player.points[2].north, 200);
  assert.equal(player.points[3].altitude, 81);
  assert.equal(player.points[4].FuelWeight, 3000);
  assert.equal(player.events.length, 2);
  assert.equal(player.points[player.events[0].index].time, 15);
  assert.equal(player.points[player.events[1].index].time, 70);
  assert.equal(player.events[1].landed, true);
});

test("a replacement pilot can start with partial data and does not inherit the first pilot's fuel", async () => {
  const { tracks } = await read(
    "#0\n100," + pose + ",FuelVolume=550\n101," + pose + ",Name=AI\\,IAS=20\n" +
    "#1\n-100\n10F," + pose + ",Name=Demo\\, Two\n#1.1\n10F,T=||95||||||,IAS=31\n");
  assert.equal(tracks.length, 2);
  assert.equal(tracks[1].id, "10F");
  assert.equal(tracks[1].name, "Demo, Two");
  assert.equal(tracks[1].points[0].east, 100);
  assert.equal(tracks[1].points[0].altitude, 95);
  assert.equal(tracks[1].points[0].FuelVolume, undefined);
});

test("legacy GPS-only positions have empty native coordinates and no invented instruments in CSV", async () => {
  const { tracks } = await read("#1\n100,T=7|51|55|10|2|37,Type=Air,Name=Demo\n#2\n100,T=|51.1||0||\n");
  const rows = csv(tracks[0]).trimEnd().split("\r\n");
  assert.equal(rows.length, 3);
  assert.equal(rows[0].split(",").length, 19);
  assert.equal(rows[2], "2,7,51.1,55,0,2,37" + ",".repeat(12));
});

test("spreadsheet output is numeric and excludes names, invalid readings and formulas", async () => {
  const { tracks } = await read("#0\n100," + pose +
    ",Pilot=private,Name==1+1,IAS=-12,TAS=NaN,AOA=181,VerticalGForce=-0.2,FuelWeight==5+2,LandingGear=5\n");
  const output = csv(tracks[0]);
  assert.doesNotMatch(output, /private|NaN|=|\+/);
  assert.equal(output.split("\r\n")[1].split(",").slice(10).join(","), ",,,-0.2,,,,,");
});

test("UTF-8 characters and CRLF can straddle read boundaries", async () => {
  const prefix = "\uFEFF" + header.replaceAll("\n","\r\n") + "0,Comments=";
  const title = "\r\n0,Title=";
  const fill = "x".repeat(256*1024 - Buffer.byteLength(prefix + title) - 1);
  const log = await parseFlight(new Blob([prefix, fill, title, "Übung\\, Test\r\n#4\r\n100," + pose]));
  assert.equal(log.title, "Übung, Test");
  assert.equal(log.tracks[0].points[0].time, 4);
});

test("unsupported, truncated and out-of-order recordings are rejected", async () => {
  await assert.rejects(parseFlight(new Blob(["not an ACMI"])), /plain/);
  await assert.rejects(read("#1\n101," + pose), /no player/);
  await assert.rejects(read("#1\n100,T=7|51|500\n"), /six or nine/);
  await assert.rejects(read("#3\n100," + pose + "\n#2\n"), /time sequence/);
});
