-- From the repository root, run: lua5.3 tests/SensorOverlay.test.lua
-- A small Tacview SDK double. Production code runs unchanged, including drawing.
local now, selected, hasData, payload = 0, nil, true, nil
local compact, native = false, true
local aperture = 12
local menu, events, drawings, labels, strips, fills = {}, {}, {}, {}, {}, {}
local function unused() end
local function register(name)
    return {RegisterListener=function(fn) events[name]=fn end}
end
local function approx(actual, expected)
    assert(math.abs(actual-expected) < 0.00001, actual.." differs from "..expected)
end
local function transform(h, t)
    assert(t == now)
    return {x=0, y=0, z=h==0x100 and 0 or -7000, longitude=0, latitude=0,
            altitude=100, roll=not compact and h==0x100 and math.pi/2 or 0, pitch=0, yaw=0,
            rotationIsValid=not compact, nativeCoordinatesAreValid=native}, h==0x100 or now<30
end
local function number(h, t, key)
    assert(t > now and t-now < 0.000002)
    local v = {RadarMode=now<8 and 1 or 0, RadarRange=14000, RadarAzimuth=30,
               RadarElevation=0, RadarHorizontalBeamwidth=aperture,
               LockedTargetMode=now>=8 and now<35 and 1 or 0}
    return v[key], v[key] ~= nil
end
local function record(h, t, key)
    assert(t > now and t-now < 0.000002)
    if key=="LockedTarget" then return "2A1", true end
    -- Tacview can return its first text value even before the sample.
    if payload then return payload, true end
    if now<16 then return "1:0;NOISE:2:60:30:0:40:2A1;DRFM:8:40:0:0:20:0",true end
    return "1:1",true
end
local function key(s, create)
    assert(not create)
    return hasData and s or -1
end
local function exists(h, t)
    assert(t == now)
    if h==0x100 or (h==0x2A1 and t<30) then return h end
end
local function toWorld(p,v)
    -- A beam pose has already composed the aircraft's roll.
    approx(p.roll,0)
    local y,z=v.y*math.cos(p.pitch)-v.z*math.sin(p.pitch),v.y*math.sin(p.pitch)+v.z*math.cos(p.pitch)
    return {x=p.x+v.x*math.cos(p.yaw)-z*math.sin(p.yaw), y=p.y+y,
            z=p.z+v.x*math.sin(p.yaw)+z*math.cos(p.yaw)}
end
local function identity(v) return v end
package.preload.Tacview195 = function()
    return {
        AddOns={Current={SetTitle=unused, SetVersion=unused, SetAuthor=unused, SetNotes=unused,
            Settings={GetBoolean=function(_, default) return default end, SetBoolean=unused}}},
        Math={Vector={LocalToGlobal=toWorld}},
        Events={DocumentLoaded=register("load"), DocumentUnload=register("unload"),
            DrawTransparentObjects=register("objects"), DrawTransparentUI=register("ui")},
        Context={GetAbsoluteTime=function() return now end, GetSelectedObject=function() return selected end},
        Telemetry={GetObjectsNumericPropertyIndex=key, GetObjectsTextPropertyIndex=key,
            GetNumericSample=number, GetTextSample=record, GetObjectHandle=exists,
            GetObjectCount=function() return 2 end,
            GetObjectHandleByIndex=function(i) return i==0 and 0x100 or 0x2A1 end,
            GetTextSampleCount=function(h) return h==0x100 and 2 or 0 end,
            GetTextSampleFromIndex=function() return "1:0",5 end,
            GetLifeTime=function() return 0,40 end, GetTransform=transform,
            GetCurrentShortName=function() return "Contact" end, InvalidPropertyIndex=-1},
        UI={Update=unused, Menus={AddMenu=unused, SetOption=unused,
                AddOption=function(_, name, _, cb) menu[name]=cb end},
            Renderer={
                GetWidth=function() return 1920 end, GetHeight=function() return 900 end,
                BlendMode={Normal=0}, CreateRenderState=identity, CreateVertexArray=identity,
                DrawLines=function(_, _, lines) drawings[#drawings+1]=lines end,
                DrawLineStrip=function(_, _, v) strips[#strips+1]=v end,
                DrawObjectVertexArray=function(p, _, v) fills[#fills+1]={p,v} end,
                Print=function(_, _, text) labels[#labels+1]=text end}}
    }
end
dofile("tacview/VTOL-VR-Sensors/main.lua")

local function draw(t)
    now, drawings, labels, strips, fills = t, {}, {}, {}, {}
    events.objects()
    events.ui()
    return table.concat(labels,"|")
end
events.load()
assert(draw(4.99)=="" and #drawings==0)
assert(draw(4.9999999):find("RADAR")) -- UTC rounding at a sample boundary
local text=draw(5)
assert(text:find("RADAR") and text:find("NOISE") and text:find("DRFM"))
assert(#drawings==3 and #strips==3 and #fills==6)
-- Positive azimuth points down at 90 degrees of right bank.
approx(drawings[1][2][1],0)
approx(drawings[1][2][2],-7000)
approx(drawings[1][2][3],-14000*math.cos(math.rad(30)))
approx(drawings[2][2][2],-5000)
approx(fills[2][1].scale,14000)
approx(fills[3][1].scale,10000)
approx(fills[3][2][6],-math.cos(math.rad(20)))
assert(#strips[1]==33 and #drawings[2]==10)
for i=1,3 do approx(strips[1][1][i],strips[1][33][i]) end
payload="1:0"
aperture=360
assert(draw(6):find("360 deg") and #strips==3 and #drawings==0 and #fills==0)
for _, arc in ipairs(strips) do
    for _, v in ipairs(arc) do approx(math.sqrt(v[1]^2+v[2]^2+v[3]^2),14000) end
end
aperture=180
assert(draw(6):find("180 deg") and #strips==3 and #drawings[1]==8 and #fills==0)
aperture=370
assert(draw(6)=="" and #strips==0 and #drawings==0)
aperture,payload=12,nil
assert(draw(10):find("LOCK  > Contact") and #drawings[1]==2 and #strips==2)
assert(draw(17):find("JAM RX") and #drawings==1)
assert(not draw(30):find("LOCK") and #drawings==0)
assert(draw(40)=="" and #drawings==0)
assert(draw(10):find("LOCK") and #drawings==3) -- rewind across removal
assert(draw(0)=="" and #drawings==0)
menu["Show radar locks"]()
assert(not draw(10):find("LOCK") and #drawings==2)
selected=0x2A1
assert(not draw(6):find("RADAR") and #drawings==2)
menu["Include unselected radar sweeps"]()
draw(6)
assert(#drawings==3)
selected=nil
payload="1:0;TX:0:-1:?:?:0:0"
assert(draw(10):find("aim unavailable") and #drawings==0)
payload="1:0;NOISE:8:50:0:0:0:0"
draw(10)
assert(#drawings==1 and #drawings[1]==2 and #fills==0) -- direction only
compact=true
payload="1:0;SAS:4:100:90:0:22:0"
draw(10)
assert(#drawings==1 and #strips==1)
approx(drawings[1][2][1],10000)
native=false
draw(10)
assert(#drawings==0) -- no zero-attitude assumption on a GPS-only pose
compact,native=false,true
payload="1:0;NOISE:4:50:400:0:20:0;UNKNOWN:8:80:0:0:30:0;bad"
draw(10)
assert(#drawings==0)
payload="1:0"..string.rep(";SAS:4:75:0:0:26:0",15)
draw(10)
assert(#drawings==8)
payload=string.rep("x",900)
assert(draw(10)=="" and #drawings==0)
events.unload()
hasData=false
events.load()
assert(draw(6)=="" and #drawings==0)
print("Tacview sensor overlay: geometry, lock lifetime, scrubbing, display options and invalid data passed.")
