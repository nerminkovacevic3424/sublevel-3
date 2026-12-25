# Phase 8 - Graphics Overhaul (+ lift fix)

The project now lives at **`D:\HorrorShooter\Horror\My project`**. Open it from there in Unity Hub with **Add → Add project from disk**. The first time, Unity rebuilds its cache, which takes a few minutes.

## One-click setup
1. Open the project and let Unity finish importing. The new textures take a minute or two the first time.
2. Run **Horror > Build Phase 8 Graphics**. It is also under Tools > Horror and Assets > Horror.
   - It runs Phases 6 and 7 first, so it is the only builder you need to run.
   - The first run also packs the textures, which takes about a minute. A progress bar shows.
3. The MainMenu scene opens. Press **Play**.

## What changed
- **Real materials.** Twelve photo-scanned CC0 materials from ambientCG (public domain), each with colour, normal, roughness and ambient-occlusion maps:

  | Surface | Material |
  |---|---|
  | Corridor walls | stained concrete |
  | Floors, ramp, ledge | worn concrete floor |
  | Ceilings | dark concrete |
  | Security office walls | white ceramic tiles |
  | Metal floors, lift floor | diamond plate |
  | Desk, locker, shelves, vent | chipped painted metal |
  | Handrails, menu pipes | rusty metal |
  | Pipes | rusted steel |
  | Crates | wooden planks |
  | Doors | riveted metal plates |
  | Lift cab | corrugated steel |
  | (reserved for the new levels) | metal walkway grating |

  The textures tile at real-world size (each block is re-meshed with UVs in metres) and line up across neighbouring wall pieces.
- **Lamp fixtures:**
  - Every lamp in the level and the main menu now has a metal shade, a glowing bulb and a cable to the ceiling.
  - The bulb follows its light: it flickers with it, goes dark in the power surge, and is red for the emergency light.
  - Bloom makes the bulbs glow.
- **Flashlight:**
  - It now has a lens pattern (a brighter hot spot, a faint reflector ring and smudges), the way real torches look.
  - It casts soft, high-quality shadows.
- **Dust:** fine motes drift in the air around you. You only see them where a light hits them, mostly in the flashlight beam.
- **Lighting:**
  - Stronger, wider ambient occlusion: corners and contact shadows are darker.
  - High-quality soft shadows.
  - Colour grading has cold shadows and warm lamp light. It's less washed out, so rust, paint and tiles read properly.
- **Lift fix:** the black figure in front of the lift doors is gone. It was the Phase 3 test object for the fear system, placed at the old dead end before the lift existed.

## Folder structure (new in Phase 8)
```
Assets/_Project/
  Textures/CC0/<Id>/   ambientCG scans (Color, NormalGL, Roughness, Metalness, AO) +
                       a generated _MetallicSmoothness.png (URP's packed format)
  Textures/Generated/  FlashlightCookie.png, SoftDot.png
  Materials/HD/        M_ConcreteWall, M_ConcreteFloor, M_Ceiling, M_Tiles, M_DiamondPlate,
                       M_PaintedMetal, M_RustMetal, M_RustPipe, M_Wood, M_DoorPlates,
                       M_Corrugated, M_Walkway, M_Bulb, M_Dust
  Generated/           BoxMeshes_Phase1_Test.asset, BoxMeshes_MainMenu.asset (re-UV'd blocks)
  Scripts/Lighting/    EmissiveSync (bulb glow follows its light)
  Editor/              Phase8GraphicsBuilder, MaterialLibrary, BoxUvMesher
```
To retune a surface, edit its `M_*` material. Tint is *Base Map* colour; tiling is the *Tiling* field, in repeats per metre. The builder re-applies these values each run, so lasting changes go in the `Specs` list at the top of `Phase8GraphicsBuilder.cs`.

## Test checklist
- [ ] **Builder:** Horror > Build Phase 8 Graphics finishes with "Done!" and the Console shows no red errors.
- [ ] **Main menu:** the corridor behind the title shows concrete walls and rusty pipes, and the hanging lamp has a glowing bulb.
- [ ] **Corridor surfaces:**
  - [ ] Walls, floor and ceiling show concrete texture with visible bumps at grazing flashlight angles.
  - [ ] The texture isn't stretched, and wall pieces join without obvious seams.
- [ ] **Security office:** the walls are tiled, and the desk and locker are painted metal.
- [ ] **Doors:** they look like riveted metal plates, and the texture moves with the door as it opens.
- [ ] **Lamps:**
  - [ ] Every lamp has a shade, a glowing bulb and a cable.
  - [ ] Flickering lamps flicker their bulbs too.
  - [ ] Using the power console makes the bulbs stutter with the lights.
- [ ] **Flashlight:** the beam shows a brighter centre and a ring, and objects cast soft shadows.
- [ ] **Dust:** specks drift through the flashlight beam.
- [ ] **Lift:** nothing stands in front of the lift doors any more.
- [ ] **Brightness:** the game is not darker overall than before. If it is, raise Settings > Brightness and tell me so I can rebalance.
- [ ] **Performance:** with Settings > Show FPS on, the frame rate is still smooth on High. Low still turns shadows off.
- [ ] **Everything from Phases 1-7 still works:** the objectives, saving, enemies and the ending.
