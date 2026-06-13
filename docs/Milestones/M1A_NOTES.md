# M1-A — Boost & Drift

## What changed
Full replacements (overwrite the originals, then re-tick **Generate C# Class**
on the .inputactions and Apply):
- `ShipControls.inputactions` → adds **Boost** (B / buttonEast) and **Drift** (LB)
- `ShipFlightController.cs` → boost + drift in the sim step
- `ChaseCamera.cs` → FOV kick and boost pull-back (needs its Ship field
  assigned, or it finds the controller on the Target automatically)

`WeaponSystem`, `Projectile`, `TargetDummy` are untouched.

## Controls (new)
| Input | Action |
|---|---|
| B (hold) | Boost — burst above max speed, handling penalty, drains meter |
| LB (hold) | Drift — nose aims freely while the ship keeps sliding; release to realign |

## The intended tech
1. **Overshoot punish:** enemy on your tail → hard brake + drift → nose
   around 180° while still sliding → fire as they blow past.
2. **Slingshot:** boost to top speed → drift → boost cuts but the speed is
   kept → free aim at 85 u/s while your meter regens.
3. **Drift-brake corner:** drift into a turn through debris, bleed speed
   with LT, release aligned with the exit lane.

## Tuning dials (in feel order)
- `realignRate` — how hard the ship "bites" when you exit a drift.
  10 = firm. Lower is floatier, higher approaches a snap.
- `driftSpeedDecay` / `driftBrakeDecay` — how long a slide is sustainable.
- `boostHandlingMultiplier` — 0.55 means boosting is a commitment.
  Raise toward 0.8 if it feels punitive in open space.
- `boostDrainRate` vs `boostRegenRate` — the economy. Current values give
  ~3s of burn and ~4.5s to full from empty.
- Camera `boostFov` / `boostPullback` — most of the *sensation* of boost
  lives here, not in the physics.

## Watch for
- `SlipAngle` (public, degrees) is exposed for HUD/VFX — it tells you how
  sideways the ship is. Useful later for drift trails.
- Boost input is ignored *while* drifting by design; if boost-during-drift
  feels like it should extend the slide, that's a one-line change — fly it
  first.
