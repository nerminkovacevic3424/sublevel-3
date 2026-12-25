# Phase 24 – Fixes and the shareable game (22 December 2026)

## Fixed
- **Health, fear, battery and stamina bars:** the colour reaches every edge (`Phase21Hud.SquareBars`).
- **Flare gun:** the flare sticks to the body part it hits, moves with it and falls with the body. Close shots no longer slip past the target.
- **Crawlers can't open doors.** They only scratch at a closed door. Other monsters still can. Setting: `Can Open Doors` in `Settings/Enemies/*.asset`.

## Sharing the game
- `D:\HorrorShooter\Builds\Sublevel3_Setup.exe`: installer, no administrator needed, with an uninstaller. Saves are kept.
- `D:\HorrorShooter\Builds\Sublevel3_Portable.zip`: the same game without installing. Unpack it and start `SUBLEVEL3.exe`.
- To make them again: Unity > **Horror > Build Game For Sharing**, then run `python D:\HorrorShooter\Installer\make.py`.

## Puzzles: 14
| Level | Puzzles |
|---|---|
| Sublevel 3 | Workshop code, fuel pipes, generator start order |
| Sublevel 4 | Morgue pattern, cage hydraulics, records code, fuse box, breakers |
| Sublevel 5 | Filter pipes, pressure valves, floodgate release |
| Sublevel 6 | West, east and south lockouts |

## Checklist
- [ ] Lose health, sprint and get scared: every bar is solid to its edges.
- [ ] Shoot a monster with a flare, then kill it: the flare falls with it.
- [ ] Close a door on a crawler: it stays outside.
- [ ] Install with the setup file, play, uninstall from Windows Settings > Apps.
