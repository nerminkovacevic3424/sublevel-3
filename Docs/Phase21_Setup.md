# Phase 21 – Furniture, hiding, map, scares and the story

Already built for you. To rebuild: **Horror > Build Phase 21 (Everything)**, or the quick **Horror > Build Phase 21 Only**.

## What changed
- **Furniture:** lockers, beds, sinks, toilets, desks, cabinets, generators, the forklift, server racks, pallets, medkits and bodies are real models. A fallen dead worker replaces the old one made of simple shapes.
- **Pipe and axe:** held upright in a proper grip, with a real wind-up, swing and return.
- **HUD:** new typeface, a compass that points to the objective, cleaner bars, room names when you enter, subtitles.
- **Flashlight:** turns itself down close to walls and pages, so it no longer makes a white hole.
- **Hiding:** 35 places, in lockers and under beds. If a monster sees you get in, it drags you out.
- **Map:** one per level. It fills in as you explore and shows doors (red means locked), hiding places, the objective and you. Opening it pauses the game.
- **Monster sounds:** all replaced with recordings. Calm monsters are mostly silent, no sound plays twice in a row, and only one is allowed at a time. The music also goes quiet between threats.
- **Scares:** nine new scenes, each happens once, and small random ones between them (steps behind you, knocking, a rattling locker, a lamp going out).
- **Story:** an opening of about 70 seconds, 21 radio and thought moments, six new documents, two bodies with names, and an epilogue before the credits.

- **Found while testing, and fixed:** saves made before this phase would have restored doors, puzzles and monsters wrongly; monsters could climb onto low crates; the end credits stopped halfway; the weapon bar showed on the ending screen.

## The story (spoilers)
In 1987 a drill in Harrow mine broke into something alive. Meridian Institute built six sublevels around it and called it a reactor. It learns people. Those who listened to it became Crawlers, those who looked at it became Stalkers.

You are Ada Varga, a mine rescue worker. Three weeks ago Meridian told you your husband Tom died in a gas leak and sealed the site. Last night his voice called you on the radio: "I'm on Sublevel 3. Come and get me." You took the rescue cage down and the cable snapped. The only way out is the surface elevator on Sublevel 6.

A voice called Okafor guides you down. Okafor is dead. The voice is the Core, which needs somebody to open the overrides that hold it shut.

## Controls added
| Key | Action |
|---|---|
| M | Map, which pauses the game (W and S show other levels you have visited) |
| E | Hide in or leave a locker or bed |
| Any key, twice | Skip the opening |

## Test checklist
1. **New Game:** watch the opening once, then start again and skip it with two key presses.
2. Listen to the first radio call and follow it to the keycard.
3. Open the map with M on every level.
4. Hide in a locker while a monster searches. Then hide while it is looking at you.
5. Stand still near a calm monster for a minute: it should be quiet most of the time.
6. Swing the pipe and the axe.
7. **Continue** an old save: the opening does not play and you are where you left off.
8. Finish the game: the epilogue comes before the credits.

## Tuning
| What | Where |
|---|---|
| Everything that is said, the opening and the documents | `Editor/Phase21Story.cs`, then Build Phase 21 Only |
| How often small scares come | `Interval` on the scare director (80 to 190 seconds) |
| Big scares: where and what | `Editor/Phase21Scares.cs` |
| How the monster sounds are mixed | `Editor/HorrorSounds.cs` (raise `Version` afterwards) |
| How often monsters make sounds | the sound intervals on each `EnemyData` |
| How quickly a monster notices you hiding | `Witness Time` on `PlayerHiding` |
| Furniture places | `Editor/Phase21Furniture.cs` |

## Credits that must stay in the game
Most new models are CC BY 4.0 and the Little Robot Sound Factory sounds are CC BY 3.0. Their authors are named in the end credits. Do not remove those names if you publish the game. Sound sources are listed in `Audio/Recorded/LICENSE.txt`.
