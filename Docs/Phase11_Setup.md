# Phase 11 – Puzzles + Level 2 ("Sublevel 4")

## Run it
1. **Stop Play mode.**
2. Menu **Horror > Build Phase 11 Level 2** (this also re-runs Phases 6–10 first, takes about a minute).
3. When the dialog says *Done*, press Play in the MainMenu scene.

## What changed
- The service lift at the end of level 1 **no longer ends the game**. Step into the cab (after restoring power):
  the door closes, the screen fades to black, the lift rumbles down, and you arrive on **Sublevel 4**.
  A checkpoint is saved on arrival.
- Sublevel 4 is built in the same scene, 60 m east of level 1 (`Phase11_Content`), so saves, objectives and
  checkpoints all keep working.

## Sublevel 4 walkthrough (spoilers)
| Area | What's there |
|---|---|
| Hub corridor | Red emergency lights only, fuse box (east wall), breaker interlock (west wall, by the shutter) |
| Cold Lab A (west) | 4 specimen tanks with numbers, a broken tank, a Crawler, **Fuse A** + the hint note on the workbench |
| Storage Bay (east) | Dark shelving maze, a patrolling Stalker, **Fuse B** at the far end of the back shelf |
| Records (west, dial-locked) | Code = tank numbers left to right (**7391**). A Stalker waits inside. **Fuse C** + incident report on the desk |
| Fuse box | Put in all 3 fuses → lights come on, generator hum, scare, 2 Crawlers break out |
| Breaker interlock | 5 breakers; each flips itself and its neighbours. Start: red-green-red-green-red. Solution: flip 1, 3, 5 |
| Shutter → Lobby | The shutter rises… and a **Brute** is waiting. Lower lift at the back = the ending |

New objectives: *Take the service lift down* → *Find three fuses and power the fuse box* →
*Set every breaker of the shutter interlock to green* → *Get through the shutter and take the lower lift*.

## New scripts
| File | Purpose |
|---|---|
| `Scripts/Core/LiftRide.cs` | Lift between levels: close door, fade, shake, teleport, checkpoint, open door (saved) |
| `Scripts/UI/ScreenFade.cs` | Full-screen black fader on the HUD |
| `Scripts/Interaction/FuseBox.cs` | N fuse slots, enables/disables objects when powered, `onPowered` event (saved) |
| `Scripts/Interaction/DialLock.cs` + `DialKnob.cs` | Combination lock with turning dials; opens a door (saved) |
| `Scripts/Interaction/BreakerPanel.cs` + `BreakerSwitch.cs` | Lights-out puzzle, needs power, opens the shutter (saved) |
| `Editor/Phase11LevelBuilder.cs` | Builds everything above |

New sounds (generated): lift travel and arrive, fuse insert, power-up, dial clicks, breaker flip, puzzle solved, generator hum, shutter.

## Tuning
- Combination: `TankDigits` in `Phase11LevelBuilder.cs` (tank labels and lock code both follow it).
- Breaker start pattern: `scramble` on `Phase11_Content/BreakerPanel`.
- Ride timing: `LiftRide` on `Phase11_Content/LiftRide` (close/fade/travel times, shake).
- Enemies, ammo and medkits: under `Phase11_Content/*` – move or delete freely, then re-run *Horror > Fix Save IDs*.

## Quick test of level 2
Open `Scenes/Phase1_Test`, move the Player to `Phase11_Content/TestSpawn` and press Play
(note: objectives will start at level 1's list; play through for the full flow).

## Test checklist
- [ ] Level 1 plays as before; with power restored, entering the lift cab starts the ride (fade, rumble, arrival ding).
- [ ] You arrive in the Sublevel 4 cab, the door opens, "Checkpoint" shows, objective = find three fuses.
- [ ] Cold Lab: bang/flicker scare on entry, tank numbers are readable, Crawler attacks, Fuse A + note pick up.
- [ ] Records door says it's locked; dials turn (0→9) and 7-3-9-1 opens it. The Stalker inside reacts.
- [ ] Storage: Stalker patrols the shelves; Fuse B reachable.
- [ ] Fuse box counts fuses (1/3, 2/3…); with all three: lights on, hum, scare, 2 Crawlers appear.
- [ ] Breakers say "no power" before the fuse box; afterwards they toggle neighbours; all green raises the shutter.
- [ ] Brute appears in the lobby; the lower lift triggers the ending screen.
- [ ] Die / Load Last Checkpoint on Sublevel 4 → you respawn on Sublevel 4 with fuses, dials, breakers as saved.
- [ ] Quit to menu and Continue → same.
