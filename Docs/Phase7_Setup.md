# Phase 7 - Polish and Optimisation

## One-click setup
1. Let Unity finish compiling. The Console should show no red errors.
2. Run **Horror > Build Phase 7 Polish**. It is also under Tools > Horror and Assets > Horror.
   - It runs the Phase 6 builder first, so you don't need to run Phase 6 separately. That rebuild includes the larger settings screen.
   - Then it adds the Phase 7 changes listed below.
   - If you re-run any earlier phase builder, run Phase 7 again afterwards.
3. The MainMenu scene opens. Press **Play**.
4. When you're happy, run **Horror > Build Windows Game** to make the playable `.exe`. Details are under "Making the Windows game" below.

## What changed

### New options (Settings, from the main menu or the pause menu)
| Option | Range | Effect |
|---|---|---|
| Field of view | 60-100°, default 70 | Camera width when not aiming (aiming still zooms) |
| Graphics quality | Low / Medium / High | See the table below |
| V-sync | on/off | Off means uncapped frame rate |
| Show FPS | on/off | Frame rate and frame time, top-right |
| Fullscreen | on/off | Borderless fullscreen or a window. Only affects the built game |

The existing options (volume, sensitivity, brightness) are unchanged. All settings are saved and survive New Game. **Defaults** resets every option.

| Preset | Resolution | Shadows | Anti-aliasing |
|---|---|---|---|
| Low | 75% | off | none |
| Medium | 90% | on (18 m) | FXAA |
| High | 100% | on (30 m) | SMAA |

### Game feel
- **Hit marker:** a small cross flashes around the crosshair when a shot or swing lands, with a dry tick. On a kill it turns bigger and red, with a low thunk. A shotgun blast plays one sound, not one per pellet.
- **Pause silences the world:** footsteps, monsters, ambience and the heartbeat all hold while the pause menu (or settings opened from it) is open. Menu clicks still play.
- Reading a note or opening the inventory still pauses time but keeps the ambience, so the tension stays.

### Optimisation
- **Shadows:**
  - The point-light shadow atlas went from 2048 to 4096. This fixes the console warning "Reduced additional punctual light shadows resolution…", which meant shadows were being drawn at half resolution.
  - One shadow cascade instead of four. The game is all indoors.
  - The shadow distance is now 30 m.
- **Static batching:** every non-moving mesh in `Level` and in the main menu `Set` is flagged Batching Static, which cuts draw calls. Anything that moves or can be used is skipped: doors, pickups, physics props and flickering lamps.
- **Audio:** the generated WAVs are re-imported as Vorbis.
  - Short effects decompress on load, so they cost no CPU when played.
  - Loops and music longer than 4 s stay compressed in memory.
- **Per-frame code review:**
  - All the expensive checks already run on timers: enemy senses on a tick, the ceiling probe every 0.2 s, interaction every 0.08 s, fear light sampling and light rescans.
  - HUD text is only rebuilt when a value changes.
  - The new FPS counter and hit marker have no `Update` cost while hidden.
- Graphics presets change the render pipeline asset only at runtime. In the editor it's put back when Play mode stops, so testing never changes the project.

### Windows player settings
- The product name is **Sublevel 3**. It starts in borderless fullscreen at the monitor's resolution, can be resized, and pauses when it loses focus.
- ⚠ Changing the product name moves where saves and settings live. Your existing test save and settings are effectively reset once. This is expected.

## Making the Windows game
1. **Horror > Build Windows Game.** The build takes a few minutes the first time.
2. The game goes to `C:\Users\User\Desktop\HorrorShooter\Build\Sublevel 3.exe`, and the folder opens when the build finishes.
3. **To share the game, copy the whole `Build` folder**, not just the .exe. You can leave out the `*_BurstDebugInformation_DoNotShip` folder.
4. If the build fails with a "module not installed" error:
   1. Open Unity Hub > Installs.
   2. Click the gear on 6000.7.1f1 > Add modules.
   3. Tick **Windows Build Support (Mono)**.

The game's save file is `%USERPROFILE%\AppData\LocalLow\<Company>\Sublevel 3\save.json`.

## Folder structure (new in Phase 7)
```
Assets/_Project/
  Scripts/
    Core/      GraphicsQuality (presets, editor-safe), CameraQualityApplier,
               GameSettings (+ FOV, quality, v-sync, FPS, fullscreen),
               SettingsApplier (+ FOV)
    UI/        FpsCounterUI, HitMarkerUI, SettingsUI (8 options),
               MenuStack (pause menu pauses audio)
    Weapons/   WeaponController (+ HitConfirmed event, SetBaseFov)
  Editor/      Phase7PolishBuilder (+ Horror > Build Windows Game),
               Phase6GameLoopBuilder (bigger settings screen),
               SoundBuilder (+ UI/HitTick, UI/KillTick)
Build/         (outside the Unity project) the playable game
```

## Test checklist
- [ ] **Builder:** Horror > Build Phase 7 Polish finishes with a "Done!" dialog and the Console shows no errors.
- [ ] **Settings layout:** in the main menu, Settings shows 5 sliders and 3 checkboxes. All are reachable with the mouse, the arrow keys and a gamepad.
- [ ] **Quality:** switching Low → Medium → High visibly changes the image. On Low there are no shadows and it's slightly softer. Turn Show FPS on to compare the frame rates.
- [ ] **Field of view:**
  - [ ] In game, Pause > Settings > Field of view widens or narrows the view immediately.
  - [ ] Aiming still zooms and returns to your setting.
- [ ] **V-sync:** with Show FPS on, turning V-sync off raises the FPS above the monitor's refresh rate.
- [ ] **Settings are kept:** stop and restart Play. All the settings are still as you left them.
- [ ] **Project not changed by testing:** after setting Low and stopping Play, the render pipeline asset (Assets/Settings/PC_RPAsset) still shows Render Scale 1.
- [ ] **Hit marker:**
  - [ ] Shooting an enemy flashes a pale cross with a tick.
  - [ ] Killing one flashes a red cross with a thunk.
  - [ ] A shotgun blast plays one tick.
- [ ] **Pause audio:**
  - [ ] Esc makes the level silent, but the menu clicks are still audible.
  - [ ] Resume brings all the sound back.
  - [ ] Quit to Main Menu from the pause menu has normal sound in the menu.
- [ ] **Note audio:** reading a note keeps the ambience playing.
- [ ] **Shadow warning gone:** the Console no longer shows "Reduced additional punctual light shadows resolution".
- [ ] **Everything from Phases 1-6 still works:** run one full playthrough, from the keycard to the power console to the lift ending.
- [ ] **Windows build:**
  - [ ] Horror > Build Windows Game succeeds.
  - [ ] `Sublevel 3.exe` starts fullscreen on the main menu and plays through to the ending.
  - [ ] Turning Fullscreen off in Settings switches it to a window.
