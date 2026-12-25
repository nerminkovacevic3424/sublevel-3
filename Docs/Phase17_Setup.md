# Phase 17 – Bigger levels, puzzles, aiming, collision, monster sounds

Run **Horror > Build Phase 17 (Everything)** to rebuild the whole game. It has already been run for you, so you only need it after changing a builder.

## What changed
**Fixes**
- **Closed doors:** monsters can no longer hit you, or squeeze, through a shut door. They bang on it for about a second and then burst in. Locked doors hold.
- **SMG and flare gun (level 1):** both now lie on their own crates. A final builder pass (`PickupSettler`) rests every pickup in the game on the surface below it. Ammo, medkits and batteries can now be grabbed from the edge of a table, but not through walls.
- **Lift after Continue:** the arrival door is opened before the checkpoint is saved. Older saves made inside the lift open it on load.

**Combat**
- Aiming: tighter spread, sights line up, less recoil and sway, slower mouse while zoomed, no sprinting. The crosshair ticks widen as your shots get less accurate.
- An empty magazine reloads by itself if you have spare ammo.
- Gunshots are louder and longer. The music dips under them.

**Sound**
- New voices for the Crawler, Stalker and Brute (the Brute used to borrow the Stalker's). They sound muffled behind walls and doors.
- New music layer that fades in when a monster is within about 18 m, even if it has not noticed you. It gets louder and higher as it closes in.

## New rooms and puzzles
| Level | New rooms | Puzzles |
|---|---|---|
| 1 – Sublevel 3 | Crew quarters, washroom, generator room, lockers, workshop | Workshop dial lock, fuel line, generator start |
| 2 – Sublevel 4 | Autopsy, morgue, loading dock, supply cage | Morgue pattern, cage hydraulics, records dial lock, fuse box, breakers |
| 3 – Sublevel 5 | Filter plant, turbine room, pump gallery | Filter loop, pressure valves, floodgate release |
| 4 – Sublevel 6 | Observation, server room, specimen lab, med bay | One lock-out puzzle for each of the three overrides |

### Solutions (spoilers)
- **Workshop lock:** `8256` (bunk numbers of Vera, Ilya, Tom, Ruth).
- **Pipe panels:** turn the pieces until the colour runs from IN to OUT.
- **Generator:** PRIME, VENT, IGNITE, CLUTCH, LOAD (after the fuel line).
- **Pattern pads:** press START, watch, repeat. Three rounds.
- **Floodgate:** LATCH, BLEED, CLUTCH, BLEED, HOIST.
- **South lock-out:** EYES, LUNGS, TONGUE, SPINE, HEART.

## Tuning
- Aim accuracy: `Settings/Weapons/*` → Aim Spread. These are set by the Phase 17 builder, so change them in `PatchWeapons`.
- How long a door holds: `Door` → Bash Time (1.1 s).
- Near music: `MusicDirector` → Near Volume, Near Radius, Near Full Radius.
- Voices and gunshots: `Editor/CreatureSounds.cs`; raise `RecipeVersion` in `SoundBuilder` to regenerate them.

## Test checklist
- [ ] Stand behind a closed door with a monster on the other side: no damage until it bursts open. A locked door never opens.
- [ ] Level 1: pick up the flare gun (first corridor) and the SMG (side room).
- [ ] Ride a lift, quit to the menu, Continue: the lift door is open and you can walk out.
- [ ] Empty a magazine: it reloads without pressing R.
- [ ] Aim down the sights with each gun: it feels steady and shots land where you point.
- [ ] Gunshots feel loud, and monsters sound threatening rather than silly.
- [ ] Walk near a monster that has not seen you: the music changes. Walk away: it fades.
- [ ] Play each level through and solve every puzzle.
- [ ] Save and Continue half way through a level: solved puzzles stay solved.
