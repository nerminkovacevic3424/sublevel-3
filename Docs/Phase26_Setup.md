# Phase 26 – Mutants and paintings (23 December 2026)

## New monsters
Made in Blender out of the game's own policeman, soldier and worker, so they keep all their animations. What they do has not changed; only how they look.

| Monster in the game | Now |
|---|---|
| Infected | Mutated **policeman**: skull opened like a flower, one swollen arm |
| Soldier | Mutated **soldier** in modern combat gear: mouth in the chest, bone blade for an arm |
| Stalker | Mutated **miner**: yellow helmet with a lamp, pickaxe grown into the arm |
| Crawler | Crushed **miner**: slit face, spines, dead legs |
| Brute | Giant **miner**: red helmet, second mouth in the stomach |
| Howler | Screaming **miner**: long split face, swollen throat |
| Overseer | The **foreman**: white helmet, a face full of glowing eyes, pickaxe |
| Warden | Giant mutant soldier since Phase 27 |

Dead policemen are now real policemen, and dead soldiers wear modern combat gear (they wore the wrong uniforms).

## Paintings
- **Main menu:** a tunnel full of mutants. The helmet lamps flicker, dust drifts, and the picture moves a little with the mouse.
- **Loading screen:** 6 pictures in turn. A new game always starts with the forest. The screen stays up at least 2.6 seconds so you can read the tip.

## Change a monster yourself
1. Edit `Tools/Mutants/recipes.py` (one function per monster).
2. In Git Bash, in `D:\HorrorShooter\Tools\Mutants`: `bash make.sh Miner` (names: Cop Soldier Miner Crawler Brute Howler Foreman). The model lands in `Out/`. Each also has a `.blend` file you can open in Blender.
3. `bash install.sh Miner` copies it into the game.
4. Unity > **Horror > Build Phase 26 Only**.

New pictures: `bash art.sh 1920 128 Miner` (width, quality, scene), saved in `Tools/Mutants/Art`; then `python install_art.py` and **Build Phase 26 Only**.
Blender 5.2.6 is in `D:\HorrorShooter\Tools\Blender` (nothing installed; delete the folder to remove it).

## Rebuild the shared game
**Horror > Build Phase 26 Only**, then **Horror > Build Game For Sharing**, then `python D:\HorrorShooter\Installer\make.py`.

## Checklist
- [ ] Main menu: picture, flickering lamps, all buttons readable.
- [ ] New Game: forest picture on the loading screen.
- [ ] Forest: the first two monsters are policemen.
- [ ] Sublevel 3: miners with helmets; a crawler on the floor, hands not sunk in.
- [ ] Sublevel 5: soldiers with a bone blade.
- [ ] Shoot one of each: they fall down properly.
- [ ] Continue your old save.
