# SCRAPWAKE
### Design Document — v0.1
*Online multiplayer 3D dogfighting in procedurally generated debris arenas, with deep salvage-based ship customization.*

---

## Premise

Three hundred years ago, two automated war fleets annihilated each other in the orbit of a gas giant called **Heth**. No crews, no survivors, no victory — just an expanding ring of dead machinery the size of a small moon, still drifting in formation, still occasionally sparking back to half-life.

The ring is called the **Wake**, and it is the richest salvage field in known space.

Players are **Vultures**: freelance pilots flying ships they have welded together from the corpses of the two fleets. Salvage law in the Wake is simple and absolute — *claims are settled by combat, wrecks belong to whoever is still flying.* Every match is a claim dispute. Every arena is a stretch of the Wake itself: shattered carriers, frozen munition clouds, kilometer-long spinal cannons drifting end over end. And every ship you destroy sheds parts you can bolt onto your own.

The fiction does load-bearing work for the design. The two dead fleets — the geometric, overbuilt **Hegemony Pattern** and the organic, adaptive **Murmur Pattern** — are the two halves of the customization tree. Procedural arenas aren't an abstraction; they are literally what a debris ring is. And the salvage premise makes the core loop diegetic: you fight over parts, with parts, inside the wreckage the parts came from.

## Design Pillars

**1. The ship is the build.** No classes, no loadout menus bolted onto identical hulls. A ship's silhouette, handling, and threat profile all follow from what's welded to it. You should be able to read an enemy's build at 800 meters and make a decision based on it.

**2. The arena is a weapon.** Debris is cover, ambush ground, and hazard. A pilot who knows how to fight inside a shattered carrier hull beats a pilot with a better ship in open space. Procgen must produce *tactically legible* spaces, not noise.

**3. Honest arcade.** The flight model goes where the nose points and never lies to you. Depth comes from speed management, positioning, and the customization tree — not from fighting the controls. Dual-stick gamepad is the native instrument.

**4. Fast to fatal.** Time-to-kill is short enough that position matters more than health pools, long enough that a caught pilot can fight back. Matches run 6–10 minutes. Death costs you the fight, never your progress.

## Core Loop

Minute to minute: spot → maneuver → commit → kill or disengage. The energy of the loop comes from speed management — throttle discipline through debris, brake-turns to force overshoots, boost gambles across open lanes.

Match to match: fly a claim dispute → earn **salvage** (currency) and occasionally **pattern fragments** (unlock material) from kills and objectives → return to the **Gantry** (hangar/garage) → spend, unlock, refit → queue again.

Session to session: progress down the two pattern trees toward a personal ship identity. The end state is not "the best ship" — it's *your* ship.

## Flight & Combat

Arcade model as built in Slice 1: velocity always along the nose, cruise/throttle/brake speed band, pitch-yaw on left stick, roll on right. Additions over the project's life: **boost** (resource-gated burst with handling penalty), **drift trigger** (momentarily decouple velocity from nose for snap-aim, the single highest-skill mechanic in the game), and **hard brake** stacking with drift for the classic overshoot punish.

Weapons split into three mounting families — **spinal** (fixed forward, high commitment), **turret** (limited gimbal, forgiving), and **bay** (missiles, mines, utility). Heat is the shared limiter: every weapon builds heat against the ship's total sink capacity, so heavy builds trade sustained fire for alpha strikes.

Damage is locational at the module level: weapons, engines, and sinks can be disabled before the hull dies. A de-fanged ship can still run; a de-engined one becomes a turret with a countdown.

## Arenas — The Wake

Arenas are generated, not designed, but generation is grammar-driven rather than pure noise. A generation pass works in three layers:

**Anchors** — one to three capital-ship hulks placed first. These are semi-authored: hand-built modular chunks (carrier bow, spine section, engine block) assembled procedurally, so interiors are flyable and readable. Anchors define the arena's tactical geography.

**Field** — mid-scale debris scattered along formation lines radiating from the anchors (the fleets died in formation; the wreckage remembers). Density follows a gradient: thick near anchors, thinning to open space, so every arena naturally has knife-fight zones and joust zones.

**Atmosphere** — micro-debris, frozen vapor, dead running lights flickering on hulks, Heth filling a third of the skybox. Pure readability and mood; no collision.

Seeded generation: a match seed produces an identical arena for all clients, so the server ships one integer instead of a level. Hazards (live munition clouds, arcing power cores, slow-tumbling spinal cannons that periodically fire on a dead circuit) are placed in the Field pass and flagged in the seed.

## Customization — The Two Patterns

Every ship starts as a bare **Frame** (light/medium/heavy — the only "class" choice, and even it is swappable). Everything else is salvage, organized as two tech trees:

**Hegemony Pattern** — the brute lineage. Armor plate, raw thrust, spinal cannons, heat sinks the size of bus engines. Hegemony builds are stat-forward and honest: more, bigger, harder. The tree rewards committing to a doctrine.

**Murmur Pattern** — the adaptive lineage. Drift extenders, sensor ghosts, gimbal assists, heat-venting maneuvers, weapons that do strange things (payloads that linger, beams that bend a few degrees). Murmur builds are rule-bending and fragile. The tree rewards cross-branch synthesis.

Cross-pattern builds are legal and intended — the welds between incompatible lineages are where the most interesting ships live. Unlocks come from salvage spend plus pattern fragments earned in matches; nothing is paid, nothing is random. Balance lever: every part has mass, draw, and heat cost against the frame's budget, so power creep is capped by physics rather than spreadsheet nerfs.

Visual rule: **every part shows on the hull.** Customization the enemy can't read is customization that doesn't exist.

## Multiplayer

Netcode for GameObjects, dedicated server-authoritative from the first networked build. Clients send the `ShipInputs` struct (already the seam in the Slice 1 controller); the server simulates and broadcasts state; clients predict locally and reconcile. Projectiles are server-spawned with client-side cosmetic prediction. Target spec: 8 players (4v4 claim disputes and free-for-all scrambles), 60Hz server sim, lag compensation for hitscan-adjacent weapons only.

Modes at launch scope: **Scramble** (FFA, first to kill count), **Claim** (4v4, control the salvage beacon), **Wake Run** (co-op vs. reactivated fleet drones — stretch goal, but the drone AI doubles as bot backfill).

## Art & Audio Direction

Junk-gothic. The Hegemony reads as brutalist industry — flat planes, stenciled markings, oxidized greens and grays. The Murmur reads as grown rather than built — ribbed, iridescent, slightly wrong. Player ships are visibly welded chimeras of both. Lighting does the atmospheric work: Heth's amber glow on one side of every object, void-black on the other, running lights and engine trails carrying readability in shadow.

Audio: no music during flight — the Wake is silent except for your own ship, radio chatter, and the sub-bass groans of hulks flexing. Music enters only in the Gantry and at match end. (Composer to be determined; the studio may know a guy.)

## Scope Guardrails

The premise is a universe; the game is one ring of it. No campaign, no walking around, no economy beyond salvage-and-spend, no more than two pattern trees, no atmospheric flight. Procgen anchors are assembled from a finite hand-built chunk library — the library grows, the generator doesn't get smarter. When in doubt, cut toward the three-second test: does it make the next dogfight better?

## Milestones

**M0 — Stick & Trigger** *(complete)*
Placeholder ship flies and shoots a target. Arcade flight model, gamepad input, raycast projectiles, chase cam.

**M1 — The Fight**
Combat is fun against a dummy that fights back. Boost, drift trigger, hard brake. Heat system. One weapon per mounting family. Locational module damage. A basic drone enemy. *Exit test: 10 minutes against three drones is genuinely entertaining.*

**M2 — The Wire**
Two clients dogfight over a network. NGO integration, server-authoritative sim with client prediction off the `ShipInputs` seam, server-spawned projectiles, join/leave flow. Ugly but honest. *Exit test: a kill registers identically on both screens at 100ms simulated latency.*

**M3 — The Wake**
Seeded procedural arenas. Anchor/Field/Atmosphere generation, first chunk library (one carrier set), debris collision, two hazard types. *Exit test: ten consecutive seeds all produce arenas you'd choose to fight in.*

**M4 — The Gantry**
Customization vertical slice. Frame plus ~12 parts across both patterns, mass/draw/heat budgets, hangar UI, builds persist and replicate over the network. *Exit test: two visibly and mechanically distinct builds fight in a generated arena.*

**M5 — The Claim**
It's a game. Scramble and Claim modes, match flow (lobby → arena → results → Gantry), salvage earn/spend loop, scoreboard, 8-player stability pass.

**M6 — The Vultures**
It's a game other people can play. Bot backfill from M1 drone AI, onboarding flight check, settings/remapping, first balance pass across the part catalog, closed playtest build.

**M7+ — The Ring**
Live-shaped iteration: second chunk library, tree expansion, Wake Run co-op, spectator/kill-cam. Deliberately unscheduled.

Each milestone is a vertical slice that ends in something flyable. We build M1 next; nothing in M2+ blocks it.

---
*v0.1 — premise and pillars stable, all numbers provisional. The Wake remembers.*
