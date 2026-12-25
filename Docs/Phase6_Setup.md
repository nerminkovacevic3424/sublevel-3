# Phase 6 - Menus, Objectives, Save Files, Ending

## One-click setup
1. Let Unity finish compiling. The Console should show no red errors.
2. Run **Horror > Build Phase 6 Game Loop**. It is also under Tools > Horror and Assets > Horror.
   - Run it after Phases 1-5. If you re-run an earlier builder, run Phase 6 again afterwards. Phase 5 in particular rebuilds content that Phase 6 hooks into.
3. When it finishes, the **MainMenu** scene is open. Press **Play** to start from the title screen.
   - To jump straight into the level, open `Scenes/Phase1_Test` and press Play as before.

The builder makes these changes:

- **Data**
  - `Settings/Objectives/Obj_1..4`. These are created once, so edits to their text are kept.
  - `Settings/ItemDatabase.asset`, refreshed on every run with every item and note in the project.
  - `Settings/BrightnessProfile.asset`.
- **Player HUD**
  - `Objective` (top-left, always visible).
  - `PauseMenu` and `Settings`.
  - `Ending` (drawn above the death screen).
- **Level**
  - `Level/ServiceLift`: the end wall gets a doorway, with a lift cab behind it.
  - `Phase6_Content` contains:
    - `GameManager`, with the SettingsApplier and a brightness Volume.
    - `Door_Lift`: a sliding door, jammed until the power is back.
    - `EndingTrigger`.
    - `PowerConsole` on the office desk.
    - `Scare_PowerSurge`.
  - The security-office door now completes "Get into the security office" when it unlocks.
  - Every door, pickup, scare, switch and enemy gets a `SaveableEntity` with a stable id.
- **Scenes**
  - `Scenes/MainMenu.unity` is rebuilt on every run.
  - Build Settings become MainMenu first, then Phase1_Test.

## Controls (new)
| Key | Action |
|---|---|
| Esc / pad Start | Pause menu (Esc again resumes) |
| Mouse, arrows/WASD, pad | Move between buttons and sliders in menus |
| Enter / Space / pad A | Press the selected button |

## The level's goal
1. **Find the security office keycard.** It is in the side room, next to the Crawler.
2. **Get into the security office.**
3. **Restore power to the service lift.** Use the console on the desk. The surge makes every light stutter and is a 45 m noise, so whatever is still alive comes running.
4. **Take the service lift at the end of the corridor.** The lift's call light turns green once the power is back. Step inside and the door shuts. Then:
   1. The lift groans away and the screen fades to black.
   2. You see your time and notes found (x / 3).
   3. The credits roll.
   4. E returns you to the menu.

## Folder structure (new in Phase 6)
```
Assets/_Project/
  Scenes/          MainMenu.unity (new, first in Build Settings), Phase1_Test.unity
  Scripts/
    Core/          GameManager, ObjectiveData (SO), ObjectiveCompleter, ObjectiveTrigger,
                   EndingTrigger, GameSettings, SettingsApplier
    Saving/        SaveSystem, SaveData, EntityRecord, ISaveable, SaveableEntity, EnemySaveState,
                   CheckpointManager (extended), CheckpointData, PlayerCheckpointState, Checkpoint
    Items/         ItemDatabase (SO)
    UI/            ObjectiveUI, PauseMenuUI, SettingsUI, MainMenuUI, EndingUI,
                   IMenuScreen (+ UsesCursor), MenuStack (shows the cursor for button screens)
    Environment/   LightFlicker
  Editor/          Phase6GameLoopBuilder (+ Horror > Fix Save IDs), SoundBuilder (+ Phase 6 sounds)
  Settings/        Objectives/, ItemDatabase.asset, BrightnessProfile.asset
```

## How saving works
- A **checkpoint** (walk-through trigger, or the automatic one at level start) does three things:
  1. `PlayerCheckpointState` captures the player: position, health, ammo, weapons, battery and medkits.
  2. The `GameManager` adds the rest: inventory (as asset names), completed objectives, play time, and a record for every `SaveableEntity`. Each record holds whether the object is active, plus the state of each `ISaveable` component on it.
  3. The snapshot is kept in memory, for death and "Load Last Checkpoint", and written to disk as JSON.
- **What survives a reload:**
  - Doors keep their locked/unlocked and open/closed state.
  - Pickups you took stay gone. Pickups now deactivate instead of being destroyed.
  - Played scares stay played.
  - The power console stays used.
  - Killed enemies stay dead.
  - Enemies that are still alive go back to where they started.
- **The file** is `save.json` in `Application.persistentDataPath`. On Windows that is `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\save.json`.
  - It is written to a temp file first and then swapped in, so a crash can't corrupt it.
  - A save with the wrong version number is ignored.
- **Settings** (volume, look sensitivity, brightness) live in PlayerPrefs, so a New Game keeps them.
- **Main menu**
  - Continue is greyed out when there's no save, and shows when you last saved.
  - New Game asks again ("Erase save and start?") if a save exists.
- **Finishing the game** deletes the save.

## Extending it
- **A new objective**
  1. Create it with Assets > Create > Horror > Objective.
  2. Add it to the GameManager's Objectives list, in order.
  3. Complete it in one of three ways:
     - Set its *Complete On Item*.
     - Use an `ObjectiveTrigger` box.
     - Add an `ObjectiveCompleter` and call `Complete()` from any UnityEvent (Door *On Unlocked* or *On Opened*, InteractableEvent *On Interact*, ScareEvent *On Scare*).
- **Something new that should be saved**
  1. Implement `ISaveable` (`CaptureState()` returns a string, `RestoreState(string)` reads it back) on the component.
  2. Put a `SaveableEntity` on the same object.
  3. After duplicating objects, run **Horror > Fix Save IDs** so the copies don't share an id.
- **A new item or note**: re-run the Phase 6 builder, or add it to `ItemDatabase` by hand, so it can be loaded from a save.
- **Testing without touching the save file**: untick *Save To Disk* on the GameManager.

## Test checklist
- [ ] **Main menu**
  - [ ] Play from MainMenu: it fades in from black, the lamp flickers, and the drone and hum play.
  - [ ] Continue is greyed out the first time.
  - [ ] Mouse hover, keyboard arrows and gamepad all move between the buttons.
- [ ] **Settings in the menu**: the sliders work. Volume changes the sound right away. Back or Esc closes it. The values are still there after restarting Play.
- [ ] **New Game**: fades out and loads the level. Top-left shows "OBJECTIVE / Find the security office keycard".
- [ ] **Pause**
  - [ ] Esc pauses: the game freezes, the cursor appears, the current objective is shown, and enemies stop.
  - [ ] Esc again (or Resume) continues with the cursor hidden.
  - [ ] Esc while reading a note only closes the note.
- [ ] **Settings in game**
  - [ ] Pause > Settings: Look sensitivity changes the turn speed and Brightness changes the image.
  - [ ] Back returns to the pause menu.
- [ ] **Objectives**
  - [ ] Pick up the keycard: "OBJECTIVE COMPLETE", then "NEW OBJECTIVE: Get into the security office", with a chime.
  - [ ] Unlock the office door: the objective changes to "Restore power to the service lift".
- [ ] **Saving and Continue**
  1. Walk through a checkpoint ("Checkpoint" notice).
  2. Pause > Quit to Main Menu. Continue is now enabled and shows the time of the save.
  3. Press Continue: you return to the checkpoint with the same health and ammo. The keycard is still in your inventory (Tab), the office door is still unlocked, and taken pickups are still gone.
- [ ] **Enemies stay dead**: kill an enemy, reach a checkpoint, die or reload, and it does not come back.
- [ ] **Load Last Checkpoint** from the pause menu works the same as dying.
- [ ] **Locked lift**: before the power is restored, E on the lift says "No power. The lift is dead." and the call light is red.
- [ ] **Power console**
  - [ ] Use it: power-up hum, "Lift power restored...", the console lamp turns green, and the objective changes.
  - [ ] About a second later every light stutters, with a sting and a bang, and enemies come to investigate.
- [ ] **Lift unlocked**: the lift call light is green and the door slides open.
- [ ] **Ending**
  - [ ] Step inside: the door shuts, the lift rumbles, the camera shakes, and enemies freeze.
  - [ ] The screen fades to black and shows "YOU ESCAPED SUBLEVEL 3" with your time and notes, then the credits roll.
  - [ ] E returns to the main menu, where Continue is greyed out again (the save is deleted).
- [ ] **HUD**: the objective, health, fear and ammo stay visible all the time (no fading).
- [ ] **Console**: no errors or warnings.
