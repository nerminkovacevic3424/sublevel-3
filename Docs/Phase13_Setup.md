# Phase 13 – Sound overhaul

Run **Horror > Build Phase 13 Sound**. It runs every earlier builder first (Phases 6–12), then adds `Phase13_Audio` to the game scene.

## What changed
- **Adaptive music** (`MusicDirector`): three looping layers (calm drone, tension pulse, chase percussion) that crossfade by what nearby monsters (within 35 m) are doing:
  - Chasing or attacking → **chase**.
  - Investigating, searching or staggered → **tension**.
  - Otherwise → **calm**.
  - A stinger hits when a chase starts. The chase layer holds for 4 s after you lose them.
  - The level 4 hold-out forces chase music for its whole length.
- **Distant sounds** (`DistantSounds`): every 18–45 s a muffled sound plays somewhere around you (metal groans, a far scream, knocking, pipe bangs, footsteps above, whispers).
- **Room reverb:** every ambient zone got an `AudioReverbZone` sized to its room (small rooms are dry, halls echo, tunnels ring).
- **Hurt muffling** (`HurtAudioFilter`): below 35 % health the world gets muffled (a low-pass on the listener), and every hit gives a short dip.
- New generated sounds: valve squeal, lever, drain, electric buzz, alarm, elevator bell, music loops and stingers. Music clips are imported as streaming to keep memory low.

## Dark sound pass (after feedback: "sounds like a happy game")
- **No melody and nothing in tune.** The bell chimes in the calm music and the drum-kit beat in the chase music are gone.
- **Calm and menu ("dread bed"):**
  - A low drone beating against itself.
  - Two notes a semitone apart rubbing together.
  - A drifting tritone, cold air, a faint ghostly whistle.
  - Bowed-metal scrapes, far-off impacts and reverse swells that suck in.
  - All of it in a huge dark reverb. The menu has its own, deeper version (`Music/Menu`).
- **Tension:** an uneven heartbeat that speeds up and sometimes skips, trembling strings in a clashing cluster, irregular ticking and rising breaths.
- **Chase:** heavy, uneven impacts (nothing to tap along to), frantic tremolo strings creeping up in pitch, a distorted pulse and metal screeches.
- **Distant sounds:** all are muffled and drowned in reverb, so they feel far away in the facility. The scream is now a human-like wail. New: a low **moan** and something heavy being **dragged**.
- **No more "success" jingles:**
  - New objective: a low thud and a sour swell.
  - Puzzle solved: heavy bolts releasing.
  - Elevator: a cracked low bell.
  - Medkit pickup: a zip and a rustle.
  - Scare stings are heavier, with a long tail.
- **Mix:** the music is balanced so the uneasy part (100–600 Hz) is audible on laptop speakers, not just deep bass that only big speakers play.
- Generated sounds are versioned (`RecipeVersion` in `SoundBuilder`): changed recipes overwrite their old WAVs once, and import settings are kept.

## Tuning
- `Phase13_Audio/MusicDirector`: Danger Radius, Chase Hold, the layer volumes and the fade speed.
- `Phase13_Audio/DistantSounds`: Interval (min/max), Distance, Volume.
- Player listener → `HurtAudioFilter`: Threshold, Min Cutoff.

## Test checklist
- [ ] Calm music plays while exploring. When a monster spots you, a stinger plays and chase music fades in, then fades out a few seconds after you escape.
- [ ] Hearing a Stalker investigate a noise brings in the tension layer.
- [ ] Every minute or so a distant sound plays (not too loud, and never on top of you).
- [ ] Shooting in the big pump hall echoes, while shooting in a small office sounds dry.
- [ ] At low health the world sounds muffled. Healing clears it.
- [ ] The level 4 hold-out plays chase music until the elevator opens.
- [ ] Nothing sounds cheerful: no chimes on objectives or puzzles, no beat in the chase music. The menu music is a dark drone.
- [ ] On laptop speakers the calm music is still audible (a low, uneasy rubbing tone), not silence.
