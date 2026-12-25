# Phase 25 – The Ward and the 1987 Drift (23 December 2026)

The mine map is unchanged. Two new levels sit between the old ones, and the whole game is harder and longer.

## New
- **The Ward** (after Sublevel 4): the lift falls and Dan wakes in a hidden hospital. **His guns are gone**; they lie on the property desk at the end. Hide, run, don't fight.
- **The Warden:** a hunter that can't be killed. He follows noise and checks lockers. A shut door holds him for a few seconds. He also comes back once on Sublevel 5 and once on Sublevel 6.
- **The 1987 Drift** (after Sublevel 5): old tunnels without light. A dead soldier at the start has **night vision goggles** (key **N**). They use the flashlight battery and, unlike the flashlight, don't attract monsters.
- **Difficulty:** New Game asks for Easy, Normal or Nightmare. Normal gives half the ammunition per box and a third fewer medkits.
- **Stamina:** about 10 seconds of sprint (was 5), full again after about 7.
- **Fear:** 4 chases, 19 new scares, 47 more bodies across all levels.
- **Story:** 5 skippable cutscenes (the explosion, the lift crash, the Warden, Tom, a longer ending), new files and tapes, 55 new voice lines.
- Old saves still work. A save that is already below a new level is not sent back to it.

## Puzzles: 21 (22 with the blast)
| Level | New puzzle | Solution |
|---|---|---|
| Forest | Mine rescue radio (optional, opens a supply box) | 96.6 (note in the truck) |
| Ward | Cell dials | 417 |
| Ward | Generator valves | STEAM, STEAM, OIL, AIR |
| Ward | Patient charts | Covered mirror: Brandt. Four straps: Room 9. Cotton: Lind |
| Ward | Surgery lamp | Switches 1, 6, 7, 5 |
| Drift | Air line to the fan | Turn the pipes until the line is closed |
| Drift | Blast the rockfall (not counted) | Dynamite from the camp, then stand well back |
| Drift | Shaft bell | MEN, LOWER, SLOW, LOWER, STOP. Then survive 40 seconds; the way round him is the gap in the wall |

The 14 puzzles of the old levels have not changed (`Phase24_Setup.md`).

## Rebuild
Unity > **Horror > Build Phase 25 Only**, then **Horror > Build Game For Sharing**, then `python D:\HorrorShooter\Installer\make.py`. Unity Hub must be running before Unity starts. Wait until Unity has finished compiling before you build, or it skips the build and leaves the old game in the folder.

## Checklist
- [ ] New Game asks for the difficulty.
- [ ] Ride down from Sublevel 4: the lift falls, you wake in the cell without guns.
- [ ] Hide in a locker while the Warden searches.
- [ ] After the surgery puzzle, run to reception and get the guns back.
- [ ] Take the goggles in the Drift and press N.
- [ ] Ring the shaft bell and get to the cage.
- [ ] Continue your old save.
- [ ] Is Normal too hard or too easy with half the ammunition?

## Credit
Rock texture: `rock_face_03`, Poly Haven, CC0 (https://polyhaven.com/a/rock_face_03).
