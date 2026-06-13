# M1-E — Module Skeleton

## Files
- `ShipModule.cs` — NEW. Damageable subsystem on a child collider.
- `ModuleAbilityController.cs` — NEW. Face buttons → combo table → abilities.
- `ShipStatus.cs` — UPDATED. Module registry, sink-dead heat penalty, respawn restores modules.
- `ShipFlightController.cs` — UPDATED (v3). Engine-dead effects, barrel roll maneuver.
- `WeaponSystem.cs` — UPDATED. Guns-dead silence, Overcharge Shot ability.
- `FieldZone.cs` — UPDATED. Module repair + multi-collider dedupe fix.
- `ShipHUD.cs` — UPDATED. Module status cluster, top-left.
- `ShipControls.inputactions` — UPDATED. Three new face-button actions.

## The locked input model (now real)
| Button | Module | Base ability |
|--------|--------|--------------|
| **A** (south) | GForce | Barrel roll (lateral dodge, dir from roll stick) |
| **B** (east)  | Engine | Boost — *unchanged from M1-A; the engine module now owns the button you've been holding all along* |
| **X** (west)  | Guns   | Overcharge shot (3x damage, 25 heat, big round) |
| **Y** (north) | Sink   | Emergency vent (-35 heat, 6s cooldown) |

Hard 1:1 ownership. A dead module's button is **silent** — no fallback.
The combo table (`ModuleAbilityController`) is keyed by (button, modifiers);
M1-E ships base presses only. M1-G adds +Pitch/+Boost rows and the rest of
the maneuver library. Adding depth = adding table entries, not rewiring.

## Scene setup
1. **Regenerate the input wrapper**: select `ShipControls.inputactions` in
   the Project window — Unity reimports and regenerates `ShipControls.cs`
   with the three new actions. (If you generated the C# class manually,
   re-tick "Generate C# Class" → Apply.)
2. **Module colliders**: under the Ship root, create 4 child GameObjects:
   `Module_Guns`, `Module_Engine`, `Module_Sink`, `Module_GForce`. Each gets
   a Box Collider (non-trigger) sized/placed sensibly — guns near the nose
   muzzles, engine at the tail, sink dorsal, GForce anywhere central (it's
   the airframe's gyros; placement is yours). Add `ShipModule` to each and
   set its Type. Keep them INSIDE the hull collider or poking out of it —
   either works; whatever the raycast hits first eats the hit.
3. **ModuleAbilityController**: add to the Ship root. Assign the
   WeaponSystem reference. Done — it finds ShipStatus and the flight
   controller itself.
4. Everything else self-wires. HUD grows the module cluster automatically.

## How it behaves
- **Hits**: full damage to hull ALWAYS; module damage stacked on top when a
  module collider is struck. Precision is a bonus, never a tradeoff.
- **Guns dead**: muzzles silent, trigger and overcharge both dead.
- **Engine dead**: speed decays to minimum and locks. No boost, no drift.
  A turret with a countdown.
- **Sink dead**: passive heat dissipation halved. You cook fast.
- **GForce dead**: no maneuvers.
- **Restoration**: respawn restores everything; a FieldZone with
  `moduleRepairRate > 0` heals modules and revives them past 25% health.
  That's the limp-home loop.

## Test sequence
1. Fly. Tap A — barrel roll with a sideways slide (hold roll stick left
   first to roll left). Tap X — heavy round, watch heat jump. Hold trigger
   to ~90% heat, tap Y — heat dumps 35.
2. Park in front of the TargetDummy's guns... we don't have one that shoots
   yet, so: aim at your own modules via a second test — easiest is to
   temporarily set a FieldZone hazard (negative repairRate) to chew hull
   while you shoot the TargetDummy, OR just lower a module's max health to
   5 and clip your own wing on debris. Honest note: until M1-F's drone
   exists, module damage is easiest to verify by adding a `ShipModule` to
   the TargetDummy's child colliders and shooting THOSE — watch its
   modules go dark if you give the dummy a HUD, or just log it.
3. Kill a module (set max health low for testing), confirm: tile goes dark
   red, button goes silent, behavior changes (engine = crawl, sink = slow
   cooling, guns = silence).
4. Fly into a repair zone — tile climbs back through amber to green,
   button works again past 25%.

## Deliberate choices (for Aeth/Wick review)
- **Boost = Engine's button.** B was already boost (M1-A); rather than
  remapping, the engine module takes conceptual ownership. Zero feel
  change, and "engine dead = no boost" was already the locked rule. The
  4-module/4-button symmetry cost nothing.
- **Module damage scale defaults to 1.0** — a module hit hurts the module
  as much as the hull. Tune per-module in the inspector.
- **Revive threshold 25%** — provisional; the limp-home loop's feel knob.
- **FieldZone dedupe**: module colliders meant ships presented 5 colliders
  to a zone → 5x rates. Fixed with one-application-per-ship-per-step.
  This was a latent bug the moment modules added colliders; flagging it
  because the fix touches existing tested behavior (zone rates now apply
  exactly once — if zones feel weaker than yesterday, they're actually
  correct now).
- **Maneuvers layer on top of flight** — steering stays live during a
  barrel roll; the roll is additive spin + a sine-envelope lateral slide.
  No control lockout. Defensive value (i-frames vs. dodge-only) is a
  deliberate open question for M1-G.
- **Cooldowns live in the ability controller**, not the modules — modules
  own state/damage, abilities own usage policy. Clean seam for G's combos.
