# Phase 19 – Brighter, sharper, new weapon sounds

Run **Horror > Build Phase 19 (Everything)** to rebuild the whole game. It has already been run for you.

## What changed
**Light**
- Ceiling lamps are stronger and reach further, unlit corners are no longer black, and the contrast and dark screen edges are softer.
- The flashlight has a wider, smoother beam and no longer burns out nearby walls.
- The Brightness slider now has more range in both directions.

**Sharpness**
- Every graphics preset draws at full resolution. Low used to draw at 75%, which was the main cause of the blur.
- Film grain is much weaker, and the colour fringe at the screen edges is gone (a little returns when fear is high). Glow is reduced. Edge smoothing and a sharpening filter are on for all presets.
- Pictures on Low and High are now equally sharp. High adds shadows and finer detail.

**Weapon sounds**
- 45 different clips mixed from real recordings. No two weapons share one: each gun has its own shot, empty click, reload sounds and draw sound, and the pipe and axe have their own hits and draw sounds.
- Reload sounds now happen when the hands do the movement. "Magazine in" used to play after the animation had finished.

**Level clean-up**
- Level 1: removed two leftover shooting-range dummies and a floating steel plate.
- All levels: floor stains and puddles were dark squares with hard edges. They now fade out.
- Level 2: the body on the autopsy table lies under a sheet instead of being a white capsule.
- Level 4: the core shows streaks of light instead of flat green.

**Bug found on the way**
- Crawlers sank into the floor and floated almost half a metre above it while crawling. They now stay on the ground.

Saves, damage, ammo and reload times are unchanged.

## Test checklist
1. Settings: set Graphics to **High** (yours was on Low, so there were no shadows). Set Brightness to taste.
2. Walk through level 1 with the flashlight off, then on.
3. Fire, empty and reload every gun. Each should sound different, and the clicks should match the hands.
4. Hit a wall with the pipe, then with the axe.
5. Level 1 corridor: no pale figures or floating plate.
6. Let a Crawler chase you: it stays on the floor.

## Tuning
| What | Where |
|---|---|
| Lamps, exposure, fog, flashlight | constants and `Atmosphere` in `Editor/Phase19PolishBuilder.cs` |
| Sharpening strength | `Sharpness` in the same file |
| The mix of each weapon | `Editor/WeaponSounds.cs` (raise `Version` afterwards) |
| When reload sounds play | weapon asset: `Reload Insert At`, `Reload End At` |
| Crawler height | monster prefab > `EnemyAnimatorBody` > `Crawl Clearance` |

## Sound credits
All recordings are CC0 (free for any use, no credit needed). The list is in `Audio/Recorded/LICENSE.txt`.

## What can still be fixed or improved
Size: S = small, M = medium, L = large.

### A. Looks unfinished
| # | What | Size |
|---|---|---|
| A1 | Furniture made of plain boxes: lockers, sinks, toilets, beds, desks, crates, the level 2 forklift, generators. Replace with real models | L |
| A2 | Medkit, ammo boxes and other pickups are still the old simple shapes next to the new guns | M |
| A4 | Wall signs and labels use a plain font and look pasted on | S |
| A5 | Bodies in the tanks and the dead worker are built from simple shapes | M |

### B. Combat feel
| # | What | Size |
|---|---|---|
| B3 | Only three monster types. Add one with a different behaviour (blind and hunting by sound, or one that hides) | L |
| B4 | The final level ends with a hold-out fight and has no boss | L |

### C. Playing the game
| # | What | Size |
|---|---|---|
| C1 | No difficulty choice | M |
| C2 | No places to hide from a monster | M |
| C3 | No map, although the levels are now large | M |
| C4 | No subtitles or captions for important sounds | M |
| C5 | One save only, no save slots | M |
| C6 | Keys cannot be changed in the settings | M |

### D. Technical
| # | What | Size |
|---|---|---|
| D1 | Short stutters when entering a new area (70–80 ms) | M |
| D2 | The project has no version history (Git), so a bad change cannot be undone | S |
| D3 | No proper release build has been made and played from start to finish | M |

Done in Phase 20: A3 (view when aiming), B1 (empty shells), B2 (hit sounds), B5 (level 3 monsters). See `Phase20_Setup.md`.

Done in Phase 21: A1 (furniture), A5 (bodies), C2 (hiding), C3 (map), and medkits from A2. C4 is partly done: speech has subtitles, other sounds do not. See `Phase21_Setup.md`.

**Suggested next:** D2 (version history), then C1 (difficulty) and D3 (release build).
