# M1-D — Corner-Bar HUD

## Files
- `ShipHUD.cs` — NEW. No other files touched.

## Scene setup (two steps)
1. Add `ShipHUD` to the same Canvas as the TargetingReticle (or any
   Screen Space - Overlay canvas).
2. Assign **Ship Status** and **Flight Controller**. Done — the bars build
   themselves at runtime. No prefabs, no sprites, no child objects to
   assemble.

## Layout
- **Bottom-left:** HULL bar. Green at full, shifts red as it drains.
- **Bottom-right:** HEAT bar. Blue when cool, orange as it climbs,
  flashes red while overheating (synced to the actual self-damage state,
  not a cosmetic threshold).
- **Top-right:** BOOST charge. You've been flying blind on this meter
  since M1-A — now you can see the ~3s burn / regen economy.
- **Bottom-center:** speed readout, whole numbers.

## Notes
- Built with legacy UI Text deliberately — zero package dependencies, and
  this HUD is a placeholder we'll restyle when real art direction lands.
  If your project strips legacy UI, tell me and I'll port it to TMP.
- All colors, bar size, and corner margin are inspector fields.
- Health/heat are event-driven (no per-frame polling of ShipStatus);
  boost/speed poll because they change every frame anyway.
- Death/respawn needs no HUD handling — the events refire on respawn and
  the bars snap back to full automatically.

## Test loop (full M1-C+D pass)
Fly. Watch speed. Boost and watch the meter drain/regen. Hold fire until
HEAT goes orange, then keep holding: red flash, HULL starts dropping.
Release, watch heat bleed off. Fly into your repair/vent zone, watch both
bars climb. Park in a hazard zone until HULL zeroes — instant respawn at
origin, bars reset.
