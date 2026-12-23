-- VTOL VR Singleplayer Recorder | Tacview 1.9.5 Lua add-on
-- Read-only. No telemetry injection, external files, networking or camera changes.
local TV = require("Tacview195")
local data, context, ui = TV.Telemetry, TV.Context, TV.UI
local render, menus, addon = ui.Renderer, ui.Menus, TV.AddOns.Current
local sin, cos, rad, sqrt = math.sin, math.cos, math.rad, math.sqrt
local EW_LENGTH = 10000 -- visual guide only, never a burn-through or effective range
local MAX_BEAMS = 8
-- Absolute UTC seconds may round just below a sample boundary (e.g. 15.6 s
-- becomes 15.59999990). Keep poses and object lifetimes at the exact cursor.
local SAMPLE_TOLERANCE = 0.000001

addon.SetTitle("VTOL VR Sensors")
addon.SetVersion("1.0.0")
addon.SetAuthor("VTOL VR Tacview Singleplayer Recorder")
addon.SetNotes("Radar sweeps, locks and directional EW. EW cones are 10 km guides.")

local options = {}
local menu = menus.AddMenu(nil, "VTOL VR Sensors")
local function option(key, label, default)
    options[key] = addon.Settings.GetBoolean(key, default)
    menus.AddOption(menu, label, options[key], function(id)
        options[key] = not options[key]
        addon.Settings.SetBoolean(key, options[key])
        menus.SetOption(id, options[key])
        ui.Update()
    end)
end
option("Radar", "Show radar sweeps", true)
option("AllRadars", "Include unselected radar sweeps", false)
option("Locks", "Show radar locks", true)
option("EW", "Show EW directions (10 km guides)", true)
option("Status", "Show sensor status", true)

-- Renderer colors use AABBGGRR. Use distinct outlines in addition to the fill.
local colors = {
    Radar = 0xe9da4b, Lock = 0x4abaff, NOISE = 0xba56ff, DRFM = 0xff91a9,
    SAS = 0x81ed77, TX = 0xcacaca, Text = 0xf2f2f2, Shadow = 0x000000
}
local bands = {[0]="?", [2]="LO", [4]="MID", [6]="LO/MID", [8]="HI",
               [10]="LO/HI", [12]="MID/HI", [14]="ALL"}
local states, meshes = {}, {}
local meshCount = 0
local function ink(kind, alpha)
    local rgba = (alpha << 24) | colors[kind]
    if not states[rgba] then
        states[rgba] = render.CreateRenderState({color=rgba, blendMode=render.BlendMode.Normal})
    end
    return states[rgba]
end

-- The native transform is relative to true north. Compose body-relative
-- azimuth and elevation with bank before pitch. A yaw-only sum is wrong in turns.
local function beamPose(p, azimuth, elevation, range)
    local a, e = rad(azimuth), rad(elevation)
    local x, y, z = sin(a)*cos(e), sin(e), cos(a)*cos(e)
    local right = x*cos(p.roll) + y*sin(p.roll)
    local up = y*cos(p.roll) - x*sin(p.roll)
    local forward = z*cos(p.pitch) - up*sin(p.pitch)
    up = z*sin(p.pitch) + up*cos(p.pitch)
    return {
        x=p.x, y=p.y, z=p.z, longitude=p.longitude, latitude=p.latitude, altitude=p.altitude,
        roll=0, pitch=math.atan(up, sqrt(forward*forward + right*right)),
        yaw=p.yaw + math.atan(right, forward), scale=range
    }
end

-- One normalized triangle strip per distinct aperture. Tacview local -Z is
-- forward. Both sides are visible and the rim is one slant range from the tip.
local function mesh(width)
    local saved = meshes[width]
    if saved then return saved end
    if meshCount >= 128 then return nil end
    local radius, z = sin(rad(width/2)), -cos(rad(width/2))
    local ring = {}
    for sign = -1, 1, 2 do
        local vertices = {}
        for i = 0, 40 do
            local phi = sign * i * math.pi / 20
            local x, y = radius*cos(phi), radius*sin(phi)
            local n = #vertices
            vertices[n+1], vertices[n+2], vertices[n+3] = 0, 0, 0
            vertices[n+4], vertices[n+5], vertices[n+6] = x, y, z
        end
        ring[#ring+1] = render.CreateVertexArray(vertices)
    end
    meshes[width] = ring
    meshCount = meshCount + 1
    return ring
end

local function point(p) return {p.x, p.y, p.z} end
local circle = {}
for i = 0, 32 do
    local phi = i * math.pi / 16
    circle[i+1] = {cos(phi), sin(phi)}
end

-- A cone with a flat base degenerates at 180 degrees. Draw the angular
-- limits of a wide search set on a sphere. Omnidirectional search has
-- three great circles and no preferred direction.
local function wideSearch(p, pose, tip, length, width)
    local toWorld = TV.Math.Vector.LocalToGlobal
    local right = toWorld(pose, {x=length, y=0, z=0})
    local up = toWorld(pose, {x=0, y=length, z=0})
    local function vertex(a, b, c)
        return {p.x+(right.x-p.x)*a+(up.x-p.x)*b+(tip.x-p.x)*c,
                p.y+(right.y-p.y)*a+(up.y-p.y)*b+(tip.y-p.y)*c,
                p.z+(right.z-p.z)*a+(up.z-p.z)*b+(tip.z-p.z)*c}
    end
    local half = rad(width/2)
    local edge = width == 360 and math.pi/2 or half
    local horizontal, vertical, rim, rays = {}, {}, {}, {}
    local origin = point(p)
    for i, unit in ipairs(circle) do
        local angle = (i-17)*half/16
        horizontal[i] = vertex(sin(angle), 0, cos(angle))
        vertical[i] = vertex(0, sin(angle), cos(angle))
        rim[i] = vertex(unit[1]*sin(edge), unit[2]*sin(edge), cos(edge))
        if width < 360 and i % 8 == 1 and i < 33 then
            rays[#rays+1], rays[#rays+2] = origin, rim[i]
        end
    end
    local state = ink("Radar", 145)
    render.DrawLineStrip(state, 1.25, horizontal)
    render.DrawLineStrip(state, 1.25, vertical)
    render.DrawLineStrip(state, 1.25, rim)
    if #rays > 0 then render.DrawLines(state, 1.25, rays) end
end

local function beam(p, az, el, width, length, kind)
    -- This recorder always writes all nine pose components. Tacview 1.9.5
    -- compacts a level, north-facing platform to five fields on Save. For
    -- those native poses, preserve the original zero attitude after reload.
    local compactNorth = p.nativeCoordinatesAreValid and p.roll==0 and p.pitch==0 and p.yaw==0
    if not ((p.rotationIsValid or compactNorth) and az and el and math.abs(az) <= 180 and math.abs(el) <= 90
            and length and length > 0 and length <= 1000000) then return false end
    local pose = beamPose(p, az, el, length)
    local toWorld = TV.Math.Vector.LocalToGlobal
    local origin = point(p)
    local tip = toWorld(pose, {x=0, y=0, z=-length})
    if kind == "Radar" and width and width >= 180 and width <= 360 then
        wideSearch(p, pose, tip, length, width)
        return true
    end
    local lines = {origin, point(tip)}
    if width and width > 0 and width < 180 then
        local cone = mesh(width)
        if cone then
            for _, handle in ipairs(cone) do
                render.DrawObjectVertexArray(pose, ink(kind, 36), handle)
            end
        end
        -- Transform three axes once, not every point on the circumference.
        local radius, forward = length*sin(rad(width/2)), cos(rad(width/2))
        local right = toWorld(pose, {x=radius, y=0, z=0})
        local up = toWorld(pose, {x=0, y=radius, z=0})
        local x = p.x + (tip.x-p.x)*forward
        local y = p.y + (tip.y-p.y)*forward
        local z = p.z + (tip.z-p.z)*forward
        local rim = {}
        for i, unit in ipairs(circle) do
            local a, b = unit[1], unit[2]
            local v = {x + (right.x-p.x)*a + (up.x-p.x)*b,
                       y + (right.y-p.y)*a + (up.y-p.y)*b,
                       z + (right.z-p.z)*a + (up.z-p.z)*b}
            rim[i] = v
            if i % 8 == 1 and i < 33 then
                lines[#lines+1], lines[#lines+2] = origin, v
            end
        end
        render.DrawLineStrip(ink(kind, 160), 1.5, rim)
    end
    render.DrawLines(ink(kind, 165), 1.25, lines)
    return true
end

local properties, sources, primary
local status = {}
local function reset()
    properties, sources, status = nil, {}, {}
end
reset()
TV.Events.DocumentLoaded.RegisterListener(reset)
TV.Events.DocumentUnload.RegisterListener(reset)

local function propertyIndexes()
    local text = data.GetObjectsTextPropertyIndex
    local number = data.GetObjectsNumericPropertyIndex
    return {
        ew=text("VTOLEW", false), target=text("LockedTarget", false),
        lock=number("LockedTargetMode", false), radar=number("RadarMode", false),
        az=number("RadarAzimuth", false), el=number("RadarElevation", false),
        range=number("RadarRange", false), width=number("RadarHorizontalBeamwidth", false)
    }
end

local function numberAt(handle, time, index)
    if index == data.InvalidPropertyIndex then return nil end
    local value, valid = data.GetNumericSample(handle, time, index)
    if valid then return value end
end

-- Build a small index once per document. The active object list can be one
-- update behind a seek, especially when rewinding across an object's deletion.
local function indexSources()
    properties = propertyIndexes()
    if properties.ew == data.InvalidPropertyIndex then return end
    for i = 0, data.GetObjectCount()-1 do
        local handle = data.GetObjectHandleByIndex(i)
        if data.GetTextSampleCount(handle, properties.ew) > 0 then
            -- GetTextSample can return the first sample even before its time.
            -- Retain the actual timestamp for both forward and reverse seeking.
            local _, first = data.GetTextSampleFromIndex(handle, 0, properties.ew)
            local born, removed = data.GetLifeTime(handle)
            if first then
                sources[#sources+1] = {handle=handle, first=math.max(first, born), removed=removed}
            end
        end
    end
end

local function label(kind, text)
    if options.Status and #status < 10 then
        status[#status+1] = {kind=kind, text=text}
    end
end

local function contact(id, time)
    if not id or #id > 8 or not id:match("^%x+$") or id == "0" then return nil end
    return data.GetObjectHandle(tonumber(id, 16), time)
end

local function shortName(handle, id)
    local name = handle and data.GetCurrentShortName(handle)
    return name and name ~= "" and name:gsub("%c", ""):sub(1,18) or id
end

local function transmitters(p, payload, selected, seen, time)
    local count = 0
    for record in payload:gmatch(";([^;]+)") do
        count = count + 1
        if count > MAX_BEAMS then break end
        local kind, band, power, az, el, width, target = record:match(
            "^([A-Z]+):(%d+):(-?%d+):([?%d.%-]+):([?%d.%-]+):([%d.]+):(%x+)$")
        band, power, width = tonumber(band), tonumber(power), tonumber(width)
        if (kind == "NOISE" or kind == "DRFM" or kind == "SAS" or kind == "TX")
            and bands[band] and power and power >= -1 and power <= 100 and width and width <= 180 then
            local aimed = beam(p, tonumber(az), tonumber(el), width, EW_LENGTH, kind)
            if aimed then seen.guide = true end
            if selected then
                local level = power >= 0 and ("  "..power.."%") or ""
                local handle = contact(target, time)
                local aim = handle and ("  > "..shortName(handle, target)) or ""
                local detail = aimed and aim or "  /  aim unavailable"
                label(kind, kind.."  "..bands[band]..level..detail)
            elseif not seen[kind] then
                label(kind, kind.."  /  other emitter")
            end
            seen[kind] = true
        end
    end
end

local function drawSource(source, time, seen)
    local sampleTime = time + SAMPLE_TOLERANCE
    if sampleTime < source.first or time >= source.removed then return end
    local h = source.handle
    local payload, valid = data.GetTextSample(h, sampleTime, properties.ew)
    if not valid or not payload or #payload > 768 or not payload:match("^1:[01]") then return end
    local p, alive = data.GetTransform(h, time)
    if not alive then return end
    local selected = h == primary
    if options.Radar and (selected or options.AllRadars) and numberAt(h, sampleTime, properties.radar) == 1 then
        local range = numberAt(h, sampleTime, properties.range)
        local width = numberAt(h, sampleTime, properties.width)
        if width and width > 0 and width <= 360 then
            local shown = beam(p, numberAt(h, sampleTime, properties.az),
                numberAt(h, sampleTime, properties.el), width, range, "Radar")
            if selected and shown then
                label("Radar", string.format("RADAR  %.1f km  /  %g deg", range / 1000, width))
            end
        end
    end
    if options.Locks and properties.target ~= data.InvalidPropertyIndex
        and numberAt(h, sampleTime, properties.lock) == 1 then
        local id, ok = data.GetTextSample(h, sampleTime, properties.target)
        if ok then
            local target = contact(id, time)
            if target and target ~= h then
                local q, present = data.GetTransform(target, time)
                if present then
                    render.DrawLines(ink("Lock", 230), 2, {point(p), point(q)})
                    if selected then label("Lock", "LOCK  > "..shortName(target, id))
                    elseif target == primary then label("Lock", "LOCK FROM  "..shortName(h, "contact")) end
                end
            end
        end
    end
    if options.EW then
        if selected and payload:sub(3,3) == "1" then label("Lock", "RADAR  /  JAM RX") end
        transmitters(p, payload, selected, seen, time)
    end
end

local function draw()
    status = {}
    if not properties then indexSources() end
    if #sources == 0 then return end
    local time, seen = context.GetAbsoluteTime(), {}
    primary = context.GetSelectedObject(0) or data.GetObjectHandle(0x100, time)
    for _, source in ipairs(sources) do drawSource(source, time, seen) end
    if seen.guide then label("Text", "EW guide  /  10 km") end
end
TV.Events.DrawTransparentObjects.RegisterListener(draw)

TV.Events.DrawTransparentUI.RegisterListener(function()
    if not options.Status or #status == 0 then return end
    local size = math.max(13, math.min(21, render.GetHeight() / 54))
    local x = math.max(16, render.GetWidth() - 22*size)
    for i, line in ipairs(status) do
        local y = 2*size + (#status-i)*1.3*size
        render.Print({x=x+1, y=y-1, scale=size}, ink("Shadow", 240), line.text)
        render.Print({x=x, y=y, scale=size}, ink(line.kind, 255), line.text)
    end
end)
