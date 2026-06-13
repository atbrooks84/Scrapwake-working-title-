# M1-C — Heat, Health & Field Zones

## Files
- `ShipStatus.cs` — NEW. Ship-wide health + heat, IDamageable, death/respawn.
- `WeaponSystem.cs` — replaced. Now reports heat per shot into ShipStatus.
- `FieldZone.cs` — NEW. Trigger volume that vents heat and/or repairs.

## Scene setup
### Make the ship a damageable, heat-tracked entity
1. Add `ShipStatus` to the **Ship root** (same object as the flight
   controller). It auto-captures spawn pose on Awake.
2. The ship root needs a **Collider** (e.g. a Box roughly hull-sized) so
   projectiles and zones can detect it. Leave it non-trigger.
3. Nothing else to wire — WeaponSystem finds ShipStatus via
   GetComponentInParent. Heat now climbs as you fire.

### Field zones
1. Empty GameObject, add a **Sphere Collider**, tick **Is Trigger**, scale
   it up (radius ~15).
2. Add `FieldZone`. Defaults: ventRate 30/s, repairRate 15/s (a combined
   repair+coolant pool).
3. To make a **hazard** instead, set either rate **negative** — e.g.
   repairRate -20 is a damage cloud, ventRate -20 is a heat cloud. Same
   component, that's the point.
4. Optional: assign a Renderer + tick Pulse Emission for a visible throb.

## How it behaves
- **Heat** climbs `heatPerShot` (7) per shot, dissipates 18/s passively.
- Above 85% heat the ship enters **overheat** and takes self-damage scaled
  by how far over it is — hold the trigger too long and you cook your own
  hull. That's your "max heat = damage" call, made continuous rather than a
  cliff so it punishes sustained fire without a hard cutoff.
- **Health** starts 100, dies at 0, respawns at spawn pose. respawnDelay
  defaults to 0 for testing — set it higher for real feel later.
- `OverheatFactor` (0..1) is exposed now so when we split weapons into
  families, each can read it and apply its own penalty (spread, self-dmg,
  ammo burn) without touching this component.

## Events exposed (for the HUD we'll build next)
HealthChanged, HeatChanged, OverheatEntered/Exited, Died, Respawned —
all normalized, all ready for bars and VFX.

## Test loop
Park a TargetDummy or a hazard FieldZone in front of you. Hold fire until
you overheat and watch your own health start dropping. Fly into a
repair/vent zone and watch both recover. Fly into a negative zone and die,
confirm instant respawn at origin.

## Deliberate choices (for Aeth/Wick review)
- Health + heat live on ONE component by design (clean netcode seam), not two.
- Overheat is continuous self-damage, not a hard lockout — matches "max heat
  = damage to ship" rather than a firing cutout.
- FieldZone uses OnTriggerStay (per-frame while inside); rates are per-second
  so they're framerate-independent via dt.
- A hazard is just a zone with a negative rate. No separate damage-zone class.
