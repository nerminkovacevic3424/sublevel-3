# Phase 5 - Interaction, Doors, Keycards, Notes, Inventory, Scares, Audio Zones

## One-click setup
1. Wait for Unity to finish compiling (spinner bottom-right). Check the Console for no red errors.
2. Menu **Horror > Build Phase 5 Interaction** (also under Tools > Horror and Assets > Horror).
   - Run after Phases 1-4. If you ever re-run an earlier builder, run Phase 4 and then Phase 5 again.
3. Press **Play**.

The builder:
- **Player prefab:** adds `PlayerInteractor`, `PlayerInventory`, `MenuStack` and a `UIAudio` source. Adds four HUD pieces under HUD: `InteractPrompt`, `Message`, `Inventory` and `NoteReader`. The death screen stays on top.
- **Level:**
  - Splits the right wall at z 3.4-4.6 and builds a **Security Office** behind it (desk, monitor light, locker).
  - Widens the runtime NavMesh so it covers the office.
- **Phase5_Content** (rebuilt on every run):
  - `Door_SecurityOffice`, keycard-locked, with a red/green reader light.
  - `Door_SideRoom`, unlocked.
  - The keycard on the side-room table, next to the sleeping Crawler.
  - Three notes, plus shells and a battery in the office.
  - Two scares: `Scare_Office` (look-at) and `Scare_Corridor` (walk-in).
  - Four audio zones: water drips, vent wind, side-room drone with creaks, and office buzz. An `AmbienceMixer` on `Ambience` turns the base hum down inside zones.
- **Data:** `Settings/Items/Keycard_Security.asset` and `Settings/Notes/*.asset`. These are created once, so your text edits survive re-runs.
- **Sounds:** generated in `Audio/Generated/Doors`, `Items`, `UI`, `Scares` and `Ambience`.

## Controls
| Key | Action |
|---|---|
| E (pad RB) | Use what you look at |
| Tab / I (pad Select) | Inventory |
| W/S or arrows | Select or scroll in menus |
| E / Enter | Read the selected note |
| Esc / Tab | Close |

While a note or the inventory is open, gameplay input is off and the game is paused.

## Folder structure (new in Phase 5)
```
Assets/_Project/
  Scripts/
    Interaction/  Interactable, PlayerInteractor, InteractableEvent, ItemPickup, NotePickup,
                  Door, DoorLock, DoorMotion, DoorEnemySensor
    Items/        ItemData (SO), NoteData (SO), PlayerInventory
    Events/       ScareEvent, ScareTrigger, AmbientAudioZone, AmbienceMixer
    UI/           IMenuScreen, MenuStack, InteractPromptUI, MessageUI, NoteReaderUI, InventoryUI
    Player/       PlayerInputHandler (+ Interact, Inventory, and a separate always-on UI map)
  Editor/         Phase5InteractionBuilder, SoundBuilder (+ Phase 5 recipes)
  Settings/Items/ Keycard_Security.asset
  Settings/Notes/ Note_ShiftLog, Note_IncidentReport, Note_TornPage
```

## How it works
- **Interaction:**
  - `PlayerInteractor` casts a thin sphere (2.2 m, about 12 times a second) from the camera.
  - Anything that inherits `Interactable` shows "[E] prompt" on screen. Walls in between block it.
  - Make your own by subclassing `Interactable`, or use `InteractableEvent` and wire UnityEvents in the Inspector.
- **Doors** (`Door`):
  - Hinged (swings away from you) or Sliding (offset, for example a shutter going up).
  - Locks: Unlocked, Keycard (needs an `ItemData`, optionally consumed) or Jammed (opens only from script with `Unlock()`).
  - Opening and closing makes a noise that enemies hear (`noiseRadius`, 7 m).
  - `DoorEnemySensor` lets moving enemies burst unlocked doors open.
  - While a door is locked, a carving `NavMeshObstacle` removes the doorway from the NavMesh, so enemies can't path through.
  - The runtime NavMesh ignores door colliders, so the doorway stays walkable once the door is unlocked.
- **Inventory:**
  - `PlayerInventory` holds `ItemData` items and collected `NoteData`.
  - Doors ask `Has(item)`.
  - Ammo, batteries and medkits keep their own counters from earlier phases.
- **MenuStack:**
  - Every full-screen UI goes through it. It turns gameplay input off, pauses the game if the screen asks for that, and routes Back, Submit and Up/Down to the top screen.
  - Key presses on the frame a screen opens or closes are ignored, so E or Tab doesn't open and close a screen at once.
  - The Phase 6 pause menu will use it too.
- **ScareEvent:**
  - Triggers: OnEnter, OnLookAt (look at a target while inside the trigger, optionally needing line of sight) or Manual (`Play()`).
  - Effects: delay, 2D sting, 3D world sound, light flicker (optionally leaving the lights off), objects shown briefly or hidden, fear spike, camera shake, enemy noise and a UnityEvent.
  - Fires once, or set it repeatable with a cooldown.
- **AmbientAudioZone:**
  - A trigger box with its own loop that fades in and out.
  - It can turn down the base hum, and can play random one-shots around the player.
  - It sleeps (Update off) when the player isn't nearby.

## Adding your own
- **Keycard door:**
  1. Create the item with Assets > Create > Horror > Item.
  2. Duplicate `Door_SecurityOffice` and set its Required Item.
  3. Put an `ItemPickup` with the same item somewhere in the level.
- **Note:**
  1. Create it with Assets > Create > Horror > Note.
  2. Make an object with a collider and add a `NotePickup` that points at the note.
- **Scare:** make an empty object, add a Box Collider (Is Trigger) and a `ScareEvent`, then fill in what it does. Put the trigger on the *Ignore Raycast* layer.
- **Audio zone:** make a box trigger, add an AudioSource (loop clip) and an `AmbientAudioZone`. Drag the scene's `Ambience` object into Base Ambience.

## Test checklist
- [ ] Look at the note on the left wall at the start: "[E] Read: Shift Log - Sublevel 3" appears.
  - [ ] Press E: the note opens, the game pauses and you can't move or look. A paper sound plays.
  - [ ] Press E or Esc: it closes and you can move again. It did not reopen immediately.
  - [ ] "Note added to inventory [Tab]" message appears.
- [ ] Right-side door near the start: E gives a rattle and "It's locked. Needs: Security Keycard". The reader light is red.
- [ ] Side-room door (water section): E opens it with a creak and it swings away from you. E again closes it with a thud.
- [ ] Opening a door near the Crawler can wake it (door noise).
- [ ] Keycard on the side-room table, with an amber glow: "[E] Take Security Keycard", then "Picked up Security Keycard".
- [ ] Tab opens the inventory with the keycard and the notes listed.
  - [ ] W/S moves the highlight with a click sound.
  - [ ] E on a note opens it; closing it returns to the inventory.
  - [ ] Tab closes the inventory.
- [ ] Back at the office door the prompt says "Use Security Keycard". E beeps, the light turns green and the door opens.
- [ ] Inside the office, look toward the far right corner: a figure appears for a moment, with a sting, the monitor light flickering and the camera shaking. The fear bar jumps. It happens only once.
- [ ] The office note scrolls with W/S (it is longer than the page).
- [ ] Walking out of the water toward the vent: a loud bang ahead and the green lamp stutters. Once only.
- [ ] Audio zones: you hear drips in the water section, wind under the vent, and a low drone with occasional creaks in the side room. The base hum gets quieter in each and comes back when you leave.
- [ ] An enemy chasing you through the side-room doorway bursts the closed door open with a bang.
- [ ] Enemies never path into the office while it is locked.
- [ ] Dying while looking at a door: the prompt disappears, the death screen covers everything, and respawn works.
- [ ] The Console shows no errors or warnings.

Note: after a respawn the inventory and opened doors keep their current state. JSON checkpoint saves come in Phase 6.
