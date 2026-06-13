# Slice 1 — Fly & Shoot Setup

## Prerequisites
- Unity 6.x, Input System package installed (Window > Package Manager).
- Project Settings > Player > Active Input Handling = **Input System Package** (or Both).
- A gamepad connected.

## 1. Import the input asset
1. Drop `ShipControls.inputactions` into your project.
2. Select it, and in the Inspector check **Generate C# Class**.
   Leave the class name as `ShipControls`, click **Apply**.
   (The flight controller constructs `new ShipControls()` directly — no
   PlayerInput component needed.)

## 2. Build the ship
1. Create an empty GameObject **Ship** at origin.
2. Child a placeholder body (e.g. a stretched Cube, scale ~(1, 0.5, 2)).
   Remember +Z is the nose.
3. On **Ship** (the root): add a **Rigidbody** (the script configures it),
   `ShipFlightController`, and `WeaponSystem`.
4. Create two empty children **MuzzleL** / **MuzzleR** at roughly
   (±0.7, 0, 1.2), Z facing forward. Assign both to the WeaponSystem
   `Muzzles` array, and drag the WeaponSystem into the flight controller's
   `Weapon System` slot.

## 3. Projectile prefab
1. Create a small Sphere (scale ~0.15), **remove its Collider** (hits are
   raycast-based), give it a bright unlit material. A Trail Renderer looks
   good but is optional.
2. Add the `Projectile` script, save as a prefab, delete from scene.
3. Assign the prefab to WeaponSystem `Projectile Prefab`.

## 4. Target
1. Create a Cube somewhere ahead of the ship (e.g. (0, 0, 60), scale 3).
2. Add `TargetDummy`. Keep its BoxCollider.

## 5. Camera
1. On Main Camera add `ChaseCamera`, assign **Ship** as Target.
2. Delete/ignore the camera's starting transform; it self-corrects.

## 6. Optional scene dressing
A few scattered cubes or a particle starfield make speed readable.
Flying in a void with nothing to reference feels broken even when it isn't.

## Controls
| Input | Action |
|---|---|
| Left stick | Pitch / Yaw |
| Right stick X | Roll |
| RT | Throttle (toward max speed) |
| LT | Brake (toward min speed) |
| RB | Fire (hold for auto) |

Pitch is non-inverted by default (stick up = nose up). Toggle `Invert Pitch`
on the flight controller if you want flight-sim convention.

## Tuning notes
- The ship never stops: `minSpeed` floor keeps the arcade feel and prevents
  degenerate turret-camping in multiplayer later.
- `inputSmoothing` is the main "feel" dial. 6 = heavy ship, 12 = twitchy.
- All speeds in world units/sec; rotation rates in deg/sec.
