local mods = require("mods")
local slope = mods.requireFromPlugin("entities.slopeNew")

local legacy = {}
for key, value in pairs(slope) do
    legacy[key] = value
end

legacy.name = "XaphanHelper/Slope"
legacy.placements = nil

return legacy