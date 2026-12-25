# Phase 22 – The forest, the brother, voices and new monsters

Already built for you. To rebuild: **Horror > Build Phase 22 (Everything)**, or the quick **Horror > Build Phase 22 Only**.

## What changed
- **Gliding monsters:** the feet now move exactly as fast as the body travels, and the body stays where the monster really is. Each kind has several walks and runs, so two of the same kind do not move alike.
- **Broken crawlers:** they drifted away from their real position while crawling. Fixed.
- **Four new monsters:** Infected (slow and weak), Howler (screams and calls others), Soldier (tough), Overseer (final boss).
- **New start:** you are Dan, a mine worker, and wake up in the forest with empty hands.
- **The forest:** path with lamps, wrecked car, police scene, army roadblock, guard hut, mine yard, mine entrance and the cage down.
- **Weapons are found on the dead:** see the table below.
- **Assault rifle:** slot 8, with its own ammunition.
- **Voices:** a narrator for the opening and ending, Dan, Tom on the radio, the army loudspeaker, and the voice from the Core. Dan gasps when something sees him, cries out when hurt and pants after a chase.
- **New opening:** the nuclear accident, the night shift that mutated, the police, the army.

## Where weapons are
| Level | Weapon | Where |
|---|---|---|
| Forest | Pipe | beside the wrecked car |
| Forest | Pistol | next to the dead policeman on the road. Taking it wakes two infected |
| Sublevel 3 | Shotgun | dead policeman, Security office |
| Sublevel 3 | Flare gun, fire axe | as before |
| Sublevel 4 | Revolver | dead guard, Records |
| Sublevel 4 | SMG | dead policeman, Storage |
| Sublevel 5 | Assault rifle | dead soldier, Filter plant |

## The story (spoilers)
Harrow is a coal mine. The Meridian Institute hid a nuclear reactor under it, built around something a drill found in 1987. Two nights ago it blew, and the radiation changed the night shift. The police who came are dead. The army sealed the forest.

You are Dan Varga, a day-shift mine worker. Your brother Tom was on the night shift. He calls you on the radio from the bottom: the road is closed, the only way out is down. But Tom has been dead since the first night. The voice is the Core, and it needs human hands to open its overrides. And you were exposed too.

## Test checklist
1. **New Game:** watch the opening, then wake in the forest without a weapon.
2. Follow the lamps. Take the pipe at the wrecked car.
3. Take the pistol from the policeman and survive the two infected.
4. Walk to the army roadblock and look at it.
5. Take the key from the guard at the hut, open the gate, ride the cage down.
6. Look at monsters from the side while they walk and run: no gliding.
7. Fight crawlers on Sublevel 3: they should stay where you see them.
8. Find the shotgun, revolver, SMG and rifle. Try the rifle with full and empty magazines.
9. Listen to Dan and Tom. Is Dan's fear right, or too much?
10. **Continue** an old save: you are where you left off, with your old weapons.
11. Finish the game: the Overseer comes last, and the epilogue is spoken.

## Tuning
| What | Where |
|---|---|
| All lines, opening, documents | `Editor/Phase21Story.cs` |
| New voice recordings | after changing a line: `VoiceLines.Export`, then `D:\VoiceTools\speak2.py`, copy the files to `Audio/Voice` |
| Forest layout and brightness | `Editor/Phase22Forest.cs` |
| Which monster stands where | `Swaps` in `Editor/Phase22Builder.cs` |
| Monster health and speed | `Settings/Enemies` |
| How often Dan gasps and pants | `PlayerVoice` on the player |

`D:\VoiceTools` (several GB) is only needed to record more lines. The game does not use it.

## Credits that must stay in the game
The new models are CC BY 4.0, so their authors are named in the end credits. Do not remove them if you publish.

| Model | Author | Source |
|---|---|---|
| Ar15 | wburton95 | https://sketchfab.com/3d-models/924e1cc70ce34c8887c3031f7658889b |
| 2001 Crown Victoria Police Interceptor | haoliu95 | https://sketchfab.com/3d-models/9f30d360cee343efb5a441978ddb57bd |
| Free Burned Police Cars | kryik1023 | https://sketchfab.com/3d-models/ad16f7085cb047b494997cf9efed5059 |
| M725 Military Ambulance | kryik1023 | https://sketchfab.com/3d-models/fbeafdb305114e4eb331d1b69d5fe094 |
| Pine Forest | fangzhangmnm | https://sketchfab.com/3d-models/ece69535f7584e099488f65f2072264e |
| Tent | venik42 | https://sketchfab.com/3d-models/979c0784868b4fdeb2b4563f65e0b5b4 |
| Mine cart Rusted | guguxa | https://sketchfab.com/3d-models/0b391322171c449fa0eb9092416fd2a6 |
| Mine Shaft Kit | DudleyLong | https://sketchfab.com/3d-models/00b563b64111430e9ebdb71ae784979c |
| Military Truck 1/2 Ton | andrewswihart | https://sketchfab.com/3d-models/5d19c751b12849eeb390d637b2b686a1 |
| Abandoned Security Hut (Low Poly) | berkgedik | https://sketchfab.com/3d-models/9dca98f815a3498aae3735ca1f074b0e |

Ground textures and plants: Poly Haven (CC0). Monsters and animations: Adobe Mixamo. Voices: replaced in phase 23, see `Phase23_Setup.md`.
