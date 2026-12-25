# Phase 12 – Levels 3–4 and the story

Run **Horror > Build Phase 12 Levels 3-4**. It runs every earlier builder (Phases 6–11) first, then adds `Phase12_Content` to the game scene. Re-run it whenever you re-run an earlier builder.

## What changed
- **Level 2 no longer ends the game.** The lower lift in the Sublevel 4 lobby is now a `LiftRide` down to Sublevel 5.
- **Sublevel 5 – Pumping Station** (x = 120):
  1. A corridor leads to the flooded pump hall. The water is **live**: a sparking cable lies in it, and wading in kills you in a few seconds. A sign warns you.
  2. In the **junction room** (east door), pull the **power cutoff**. The hall lamps and the cable go dead, red emergency lights come on, and a Stalker and two Crawlers wake up in the dark.
  3. The **control room** (west side of the hall) holds the **pressure manifold**: three valves and three gauges. Each valve moves two needles (chart note on the desk). Get all three needles into the green. Solutions: every valve one quarter turn from its start, or three.
  4. The hall **drains**. The ramp into the pit opens, and the Brute that was under the water gets up.
  5. At the bottom of the pit: a body, the **lift override key** and a letter. The floodgate in the south wall leads to the service lift.
- **Sublevel 6 – Containment Core** (x = 180):
  1. A huge hall around the glowing Core, with west, east and south wings.
  2. Disengage the **containment override** lever in each wing. Each one is guarded. The console in the south wing shows a lamp per override.
  3. When all three are off, the **call button** lights up. Press it and you must **survive 75 seconds**: an alarm blares, noise draws everything toward you, and waves arrive at set times (Crawlers, a Stalker, then a Brute at 45 s).
  4. The elevator opens. Step in to finish the game (the real ending).
- **Story:** six new notes (pump log, manifold chart, Tom's letter, Dr. Hale's journal, Protocol 9, final entry) tell what the Core is.
- **Sounds:** valve squeal, heavy lever, drain gurgle, electric buzz, alarm and elevator bell (SoundBuilder).

## New scripts
| Script | Does |
|---|---|
| `StateSwitch` | A one-way lever: switches object lists on/off, fires an event, and is saved. |
| `CounterGate` | Counts events (the overrides), lights lamps and opens at its target. Saved. |
| `ValvePuzzle` / `ValveWheel` | The pressure manifold puzzle. Saved. |
| `WaterLevel` | Drains water, removes blockers, fires On Drained. Saved. |
| `HoldOutEvent` | The timed survival finale with waves, noise and countdown messages. |

## Tuning
- Live water damage: the `LiveWater` DamageZone (12 damage per 0.4 s).
- Hold-out length and waves: `Sublevel6/SouthWing/HoldOut` (Duration, Spawns plus Spawn Times).
- Valve start positions and target: `ValveManifold` (Start Positions {0,2,3}, Target 2).

## Test checklist
- [ ] The level 2 lower lift (after the breakers) fades and arrives in Sublevel 5.
- [ ] Walking into the hall water before cutting the power hurts fast. The warning sign is readable in the corridor.
- [ ] The cutoff: the hall goes dark, red lights come on, monsters wake up, and the objective advances.
- [ ] Valves: each turn moves two needles. The solution drains the water in about 10 s, and the Brute climbs out of the pit.
- [ ] Before draining, the pit ramp top is blocked. After draining you can walk down.
- [ ] The key picks up, and the service lift then opens and rides to Sublevel 6.
- [ ] Each override lever lights one console lamp. After three, the call button turns green.
- [ ] The hold-out shows a countdown. Waves appear, and the elevator opens at 0.
- [ ] Walking into the elevator plays the ending.
- [ ] Save/quit mid-level, then Continue: levers, valves, water and the console keep their state.
