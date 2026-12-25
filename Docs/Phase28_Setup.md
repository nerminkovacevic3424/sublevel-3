# Phase 28 – The whole story (24 December 2026)

The game now tells the story in [Phase28_Story.md](Phase28_Story.md), from the 1987 tape to the last tape after the credits.

## Two new buttons
| Key | Gamepad | What it does |
|---|---|---|
| **T** | Left shoulder | Answer the radio. A small box appears when it waits for you. You can also stay silent. |
| **V** (hold) | Press right stick | Hum. Crawlers and Howlers stand still for a few seconds. Others can hear you. |

The game counts your answers. If you **never** answer, you get a different ending.

## The scenes
| # | Scene | Where it starts |
|---|---|---|
| 1 | Harrow, 1987: the tape | New game |
| 2 | Waking up with Tom's radio | New game |
| 3 | The roadblock | Forest, past the police cars, once you have the gun |
| 4 | The monsters in the side tunnels | The cage ride down. They stand closer each time. |
| 5 | The telephone | Level 3, security office |
| 6 | Bed seventeen | The lift from level 4 falls |
| 7 | The Warden on his round | Ward, outside your cell. The first time he would kill you, he puts you back to bed instead. |
| 8 | Dr. Hale | Ward, the office. Afterwards press E at the desk to ask more. |
| 9 | The first override | Level 4, beside the lower lift |
| 10 | The second override: 1987 | Level 5, beside the core lift. **You have to answer.** |
| 11 | Krall lets you go | The drift, at the cage. He gives you his key. |
| 12 | Tom | Level 6, behind the last door |
| 13 | The last override | Level 6, Tom's room |
| 14 | Dawn | After the elevator |
| 15 | The second tape | After the credits |

Press any key twice to skip a scene.

## The three endings
1. **His brother's voice**: open the last override and take the elevator.
2. **The seventeenth bed**: read Tom's letter, leave the plate closed and climb the ladder in his room.
3. **Never answer it**: the same ladder, if you have never pressed T on the radio.

## Level 6 is different now
1. Clear the three lock-outs and pull the three levers. They draw the bolts of the last door (east wing).
2. Open it with Krall's key.
3. Lift Tom's hand off the plate, then put your own there. Now the elevator has power.

## The reactor
A burst vessel, its lid thrown against the ceiling, and a living thing growing out of it. It has glowing veins and a heartbeat. Made in Blender: `Tools/Core/core.py`.

## The hand plates and the bodies
- Dan now uses his **left** hand on all three plates, so it fits the drawn outline. The palm rests on the steel.
- Tom sits along the wall in a natural pose, his left palm on the plate above him and the letter on his leg.
- The dead bodies in the forest, the mine and the ward are now dead **monsters**: changed miners, policemen and soldiers. The bodies in the glass tanks too.
- In the first elevator ride, changed miners and a policeman stand in the side tunnels and look at you.
- Waking up: Dan holds an open hand up against the sky, and the radio lies in his palm with his fingers round it.
- The telephone: the crawler gets up at the desk, takes the receiver and holds it to its ear.
- Everybody who speaks in a scene has a name in front of the words (DAD, TOM AGE 8, DANNY AGE 4, CRAWLER, ...). In 1987 you look up at Tom, and he holds your hand.
- Dr. Hale looks like a doctor (white coat, stethoscope, name badge) with wound gauze instead of the cap, and writes who they are in the scene and at the desk.
- The people in the scenes have eyes now. Before, their eye sockets were empty.
- Still people: Tom, the men shot in the roadblock scene, and whoever lies under a sheet or in a closed body bag.

## Signs, notes and labels
- Room names are on real enamel plates, screwed to the wall: white for rooms, blue for labs and medical rooms, red for danger, yellow for lifts and warnings, green for the way out, wood in the 1987 tunnel. New or changed names: run `SignPlates.List` in Unity, then `Tools/Signs/signs.py`, then `Phase28Builder.BuildOnly`.
- Notes are written by hand: three handwritings and inks on a creased, ruled sheet. The sheets lying about show their own words. After changing a note's words: `Tools/Notes/pages.py`.
- Names above things you can pick up are small and pale, without a box, and only show from about 2.5 metres.
- The words "[T] Answer the radio" were missing (only the box and the line showed). They are back.
- Your cell in the Ward: the card on the bed is now a patient file on a clipboard (photo, form, stamp), with more doctor's files and a second page to read on a small table. The bed number is a plate. The count on the wall is scratched into it; the code is still 4 1 7. Pictures: `Tools/Notes/file17.py` and `Tools/Signs/scratches.py`.
- Fonts: Kalam, Patrick Hand and Reenie Beanie (SIL Open Font License, named in the credits; licence text in `FONT_LICENCES.txt`).

## Pipe puzzles
The old sound is gone. Turning a pipe is now a short, dull metal click, with four versions.

## What differs from the script
- The Ward stays between levels 4 and 5, as the map already was.
- Old saves still work. They count as "answered".

## Change something yourself
| What | Where |
|---|---|
| What is seen and said in a scene | `Editor/Phase28Scenes.cs` |
| Where a scene starts, Tom's room, the plates | `Editor/Phase28Places.cs` |
| Poses of the dead monsters | `Editor/DeadWorker.cs` |
| Poses of Dan and Tom | `Editor/Phase28Figures.cs` |
| Radio calls and notes | `Editor/Phase21Story.cs`, `Editor/Phase25Story.cs` |
| How far the hum reaches, how long it works | `PlayerHum` on the Player prefab |

Then run **Horror > Build Phase 28**. `ScenePhotos.All` photographs every shot into `Temp/Shots`.

## Checklist
- [ ] New game: tape, title, waking up.
- [ ] Answer Tom with T. Another time, stay silent.
- [ ] Walk past the police cars: the roadblock.
- [ ] Waking up: do the hand and the radio look right?
- [ ] Cage ride: monsters in the side tunnels.
- [ ] Level 3 office: the telephone. Can you see who answers it? Then hum near a Crawler.
- [ ] Turn a pipe: is the sound fine now?
- [ ] Level 4: the plate beside the lift. Left hand, not sunk in?
- [ ] The dead monsters: does any float or lie half in the floor?
- [ ] Ward: let the Warden catch you once.
- [ ] Dr. Hale: the bandage and coat. Press E a few times (9 pages).
- [ ] Level 5: the brass cover, then say your name. Is it clear which child speaks?
- [ ] Drift: Krall at the cage.
- [ ] Level 6: reactor, last door, Tom.
- [ ] Room signs: readable in the dark with the flashlight?
- [ ] Read three notes. Is every handwriting easy to read?
- [ ] The cell: can you read the count on the wall and both pages about bed 17?
- [ ] Pickup labels: quiet enough, but still helpful?
- [ ] Radio call: do you see "[T] Answer the radio"?
- [ ] All three endings.
