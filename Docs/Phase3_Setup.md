# Phase 3 – Health, damage and fear

## One-click setup
In Unity: **Assets → Horror → Build Phase 3 Health and Fear** (also under **Horror** / **Tools → Horror**).

Builder order matters: **Phase 1 → Phase 2 → Phase 3**. If you ever re-run an earlier builder, run the later ones again afterwards (Phase 1 rebuilds the Player from scratch; Phase 2 rebuilds the weapons that Phase 3 links to). Your settings assets are kept.

## Controls (new)
| Action | Keyboard | Gamepad |
|---|---|---|
| Use medkit | H | D-pad down |

## What's in the test corridor
- **Steam leak** on the right of the metal floor (orange light): 8 damage every 0.5 s while you stand in it. Walk around it on the left.
- **Medkits** (white boxes with a red cross): near the start on the right, on the metal floor on the left, and on the ledge. You start with 1 and carry at most 3.
- **Checkpoints** (invisible, green box in the Scene view) across the corridor at the start of the metal floor (z 10) and before the vent (z 23). "Checkpoint reached" shows at the top of the screen.
- **The presence**: a black figure at the far end, below the ledge. Standing near it raises fear fast, even in light.

## New files
```
Assets/_Project/
  Scripts/
    Combat/    Health, DamageZone
    Player/    VitalsSettings, FallDamage, PlayerDeath
    Healing/   PlayerMedkits, MedkitPickup
    Fear/      FearSettings, PlayerFear, FearSource, FearEffects
    Feedback/  DamageFeedback, HeartbeatAudio
    Saving/    CheckpointData, CheckpointManager, Checkpoint, PlayerCheckpointState
    UI/        DeathScreenUI, MedkitHUD, CheckpointNoticeUI
  Editor/      Phase3VitalsBuilder
  Settings/    VitalsSettings, FearSettings, FearVolumeProfile, LowHealthVolumeProfile
  Prefabs/Pickups/Medkit
  Textures/    UI_DamageEdges (generated)
  Audio/Player/Generated/  Heartbeat, Whispers, Hurt_1, Hurt_2, MedkitUse, Death (placeholders)
```
Changed: `PlayerLook` (camera shake, fear sway, set view), `PlayerSettings` (shake and sway), `PlayerInputHandler` (H), `WeaponController` (weapons lower and lock while healing or dead), `Flashlight` (restore battery).

## How it works
- **Health** is one component shared by the player and (Phase 4) enemies. It implements `IDamageable`, so bullets, steam, falls and claws all damage it the same way. It never regenerates.
- **Medkits**: H starts a 2 s heal. The gun lowers, a medkit comes up, and the bar under the dot fills. You only use up the kit (+40 health) when the bar completes. Sprinting or firing cancels it and keeps the kit. You can't heal at full health.
- **Fall damage**: landing faster than 10 m/s (a drop of about 2.5 m) hurts. 22 m/s kills. The test corridor has no drop that high.
- **Getting hurt**: the screen edges flash red (stronger for bigger hits), the camera shakes, fear spikes, and you hear a thud.
- **Low health** (below 35%): the picture desaturates, the red edges pulse with your heartbeat, and the heartbeat speeds from 70 to 150 BPM as you get closer to death.
- **Fear** (purple bar, 0–100):
  - Light is measured 5 times a second from every lamp in range that isn't blocked by a wall.
  - Darkness raises fear and good light lowers it. Your flashlight only helps a little.
  - Threats (`FearSource`) raise fear even in light. Phase 4 enemies will carry one.
  - From about 45% the screen warps, colours fringe and the edges darken. From 50% your aim slowly drifts. From 55% whispers start.
- **Death**: controls stop, the gun drops, and the camera falls onto its side. The screen then fades to black and shows **YOU DIED** with **Load last checkpoint**.
- **Checkpoints**: loading one reloads the scene, so pickups, dummies and (later) enemies reset. You come back with the health, ammo, medkits, battery and weapons you had when you reached it. A checkpoint is also saved automatically when the level starts. Phase 6 will add saving to disk.

## Tuning
- Medkits, fall damage, feedback strength, heartbeat, death timing, sounds: `Settings/VitalsSettings`.
- How fast fear rises and falls, and where each effect starts: `Settings/FearSettings`.
- How fear and low health look: `Settings/FearVolumeProfile`, `Settings/LowHealthVolumeProfile`.
- Shake and sway strength: `Settings/PlayerSettings` → Camera shake and fear sway.
- Max health or god mode: Player prefab → **Health** (Max Health, Invulnerable).
- Real sounds: drag your clips into the slots on `VitalsSettings`. Whispers go on Player → Audio_Whispers.

## Test checklist
- [ ] Press Play: HEALTH (full, red), FEAR and BATTERY bars are bottom-left, with `MEDKITS 1 / 3 [H]` above them.
- [ ] Stand in the dark part of the corridor with the flashlight off: FEAR rises. Turn the flashlight on: it rises more slowly. Stand under a lamp: it falls.
- [ ] Let fear climb high: the screen warps and breathes, colours fringe, whispers fade in, and the view drifts slightly even when you don't touch the mouse.
- [ ] Walk near the black figure at the end: fear rises quickly, even with the flashlight on.
- [ ] Step into the steam: the edges flash red, the camera shakes, you hear thuds, and HEALTH drops.
- [ ] Below about 60% health a heartbeat starts. Below 35% the colour drains and the red edges pulse with each beat. The beat gets faster the lower you go.
- [ ] Press H while hurt: the gun lowers, a medkit appears, and the progress bar fills. After 2 s you get +40 health and the count goes down by 1.
- [ ] Press H, then sprint or click: healing cancels and the count stays the same.
- [ ] H at full health does nothing.
- [ ] Walk over a medkit: the count goes up (max 3; at 3 the box stays).
- [ ] Walk onto the metal floor: "Checkpoint reached" appears at the top.
- [ ] Spend some ammo, then stand in the steam until you die: the camera falls sideways, then a black fade, **YOU DIED**, and the mouse cursor appears.
- [ ] Click **Load last checkpoint**: you're back just past the metal-floor checkpoint with the health, ammo and medkits you had there. Dummies and pickups are reset.
- [ ] Die before reaching any checkpoint: loading puts you back at the start.
