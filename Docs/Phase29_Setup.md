# Phase 29: voice, doors and menu clicks

## What was wrong
- **The filter on Dan's voice:** speech went through the echo zone of whatever room you stood in (cave, sewer pipe, hallway) and through the muffling of a badly hurt player. On top of that the old recordings were squeezed hard and copied from an old, dull source.
- **Doors and menus:** made by a synthesiser, not recorded.

## What is new
- **Dan:** all 114 lines recorded again with a new voice. The acting still follows a frightened performance; the voice comes from a clean recording that somebody donated for voice cloning (CC0). The Core's imitations of him are made from the new lines.
- **Speech is never filtered by rooms any more** (`Scripts/Core/ClearSpeech.cs`). Tom's radio, the tapes and the loudspeakers keep their own sound: it is part of the recording.
- **Doors:** real handles, hinges and steel doors, four sets, so neighbours sound different. The slam comes when the door is really shut. Lifts, gratings, shutters, the mine gate, lockers, locked doors and keys are recorded too.
- **Menus:** an old wall switch. Every button now clicks when pressed; before, some were silent.

## Changing things
- Another voice for Dan: listen to `VoiceSamples/Dan_new.html`, then in `D:/VoiceTools`: `speakdan.py <voice> 0 1 <folder>`, `echo29.py <folder>`, and copy the files over `Audio/Voice`.
- Door and menu sounds: change `Tools/Sounds/mix.py`, run it, then `Phase28Builder.BuildOnly`.

## Checklist
- [ ] Main menu: moving over buttons ticks softly, pressing clicks, New Game starts with a heavy switch.
- [ ] Dan's first words in the forest: clear, no echo, no "pipe".
- [ ] The same in the tunnels and when badly hurt: the world gets dull, his voice stays clear.
- [ ] Open and close three doors next to each other: they differ, and the slam fits the movement.
- [ ] A locked door, a door with a key, a lift, a shutter, a locker.
