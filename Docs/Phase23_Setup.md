# Phase 23 – Scared voices, a real miner, moving lifts and a new lobby

Already built for you. To rebuild: **Horror > Build Phase 22 (Everything)** (these changes are part of it).

## What changed
- **Static noise gone:** it came from the forest wind, every footstep on forest ground, and the vent wind in eight rooms. All three are now dull and quiet, with an owl now and then. The hiss in Tom's radio lines and the radio's noise bursts are gone too.
- **Voices are louder than everything else:** wind, music and room sounds go down while somebody speaks.
- **All voices are new:** American speakers. Dan's voice follows an actor who recorded fear on purpose.
- **New player:** green jacket, striped shirt, jeans, brown shoes and bare hands.
- **New grips:** with handguns the left hand now cups the right one from below, so you can see both. The guns sit a little higher and further forward.
- **Moving lifts:** the door shuts and you see the shaft slide past the bars, with depth marks and a floor display. You can look around during the ride. No black screen.
- **The mine cage:** it gets stuck in the dark for a moment, then opens onto Sublevel 3 and you walk out. No fall, no waking up.
- **Sublevel 3:** the crouch crawl before the lift is gone. There is a lift lobby and lamp room in its place.

## Test checklist
1. **New Game:** stand still in the forest. Low wind and an owl, no static.
2. Listen to Dan, Tom, the narrator and the army. Can you hear fear? Is any line strange?
3. Look down: jacket, jeans and shoes.
4. Look at both hands with the pistol, revolver and flare gun: still, aiming and reloading.
5. Raise the gate, ride the cage down, and walk out at the bottom.
6. Walk to the end of Sublevel 3: the lobby should make sense, with no crouching.
7. Ride the other three lifts.
8. **Continue** an old save.

## Changing Dan's voice
`D:\HorrorShooter\VoiceSamples\Dan_scared.html` has six voices. The game uses **voice A**. For another one:

| Letter | A | B | C | D | E | F |
|---|---|---|---|---|---|---|
| Speaker number | 1069 | 1086 | 1044 | 251 | 1023 | 1059 |

In `D:\VoiceTools`: `venv\Scripts\python speak2.py 0 1 newfolder NUMBER`, then copy the wav files to `Audio/Voice`.

## Tuning
| What | Where |
|---|---|
| How far other sounds go down for voices | `Hush` in `Scripts/UI/SubtitleUI.cs` (0.35) |
| Wind | `Forest_Wind` in `Editor/HorrorSounds.cs`, volume in `Editor/Phase22Forest.cs` |
| Lift speed, stuck time | `LiftRide` on each ride; built in `Editor/Phase22Lifts.cs` |
| Lobby | `Editor/Phase22Lobby.cs` |
| Grips | `LeftAround` and `RightOnGrip` in `Editor/WeaponArt.cs` |
| Clothes | `D:\HumanTools\human.py` makes `Body.glb` and `Arms.glb` |

## Credits that must stay in the game
| What | Licence | Source |
|---|---|---|
| Voices made with Chatterbox by Resemble AI | MIT | https://huggingface.co/ResembleAI/chatterbox |
| Dan's voice: CREMA-D recordings | ODbL 1.0 | https://github.com/CheyneyComputerScience/CREMA-D |
| Tom, narrator, army: LibriTTS-R recordings | CC BY 4.0 | https://huggingface.co/datasets/mythicinfinity/libritts_r |
| Owls: BigSoundBank | CC0 | https://bigsoundbank.com |
| Player and clothes: MakeHuman | CC0 | https://static.makehumancommunity.org/assets/assetpacks.html |

The voices are generated, but they imitate the voices of real people who recorded for these open collections. Before selling the game, check that this is allowed where you publish, or use a hired actor.
