# M1-B — Targeting Reticle (SF64 dual reticle)

## Files
- `TargetingReticle.cs` — NEW
- `Projectile.cs` — replaced (adds the AnyHit event for hit pulses)
- `WeaponSystem.cs` — replaced (exposes MuzzleVelocity; no behavior change)

## Scene setup
1. GameObject > UI > Canvas (Screen Space - Overlay).
2. Two UI Images as children: **NearReticle** (~80px, e.g. an open ring or
   four corner brackets) and **FarReticle** (~40px, e.g. a dot or small X).
   Built-in sprites work as placeholders; reticle PNGs are a good first
   image-gen target when we get to graphics prompts.
3. Add `TargetingReticle` to the Canvas. Assign Ship, WeaponSystem, the two
   RectTransforms. Camera defaults to Main.

## The design point
The reticles project along the TRUE shot path — muzzle velocity plus
inherited ship velocity — not the nose. Consequences you'll feel:
- Normal flight: both reticles sit dead ahead. Line them up = on target.
- During a drift, the pair slides off-nose toward your travel vector,
  showing where rounds will actually go. The reticle is how you aim a
  drift shot.
- At high speed the far reticle leads slightly through turns. That's the
  velocity inheritance being honest.

Reticles tint red when a damageable target is under the gun (spherecast,
`senseRadius` controls forgiveness). The far reticle pulses on a damaging
hit — SF64's confirmation flash.

## Tuning dials
- `nearDistance` / `farDistance` — the depth spread. Wider = stronger
  parallax = easier depth read, but more screen travel.
- `screenSmoothing` — 30 is stiff and honest. Drop toward 12 if it
  jitters with the camera lag.
- `senseRadius` — aim-assist forgiveness for the red tint only (it never
  affects actual hits).
