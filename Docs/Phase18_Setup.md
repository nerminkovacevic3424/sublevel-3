# Phase 18 – Player model and real weapon models

Run **Horror > Build Phase 18 (Everything)** to rebuild the whole game. It has already been run for you.

## What changed
**Weapons**
- All seven weapons are now textured, real-size models instead of basic shapes. The same models lie in the levels as pickups, and the weapon menu icons are drawn from them.
- Parts move: pistol slide and hammer, revolver cylinder and hammer, shotgun pump, Uzi bolt, flare gun barrel, triggers.
- Each gun has its own reload. Pistol and SMG: magazine out, new one in (the pistol slide is then racked). Revolver: cylinder swings out. Shotgun: shells one by one, then a pump. Flare gun: breaks open.
- Sights line up when aiming. On the SMG you look through the ring; on the shotgun you use the bead.
- A soft light only touches what you hold, so guns stay readable in the dark.

**Player**
- Gloved, sleeved arms. The fingers are fitted to each weapon's shape, and the arms stay attached to your shoulders while the gun moves.
- A full body: look down to see your legs and boots. They step to match your speed and direction, crouch, and stand on slopes and crates.
- The body casts a shadow from the level's lights. Your own flashlight ignores it on purpose, otherwise it would only light up your back.

Damage, ammo, reload times and save games are unchanged.

## Test checklist
1. Walk, sprint, crouch and jump while looking down. The feet should not skate.
2. Equip slots 1–7. Every gun has hands on it.
3. Hold right mouse with each gun: the sights sit on the crosshair.
4. Reload each gun, once half full and once empty.
5. Swing the pipe and the axe.
6. Stand under a ceiling lamp and look at your shadow.
7. Level 1: the flare gun, SMG, revolver and wall axe are the new models.

## Tuning
| What | Where |
|---|---|
| Gun position, sight height, how close it comes when aiming | `Editor/WeaponArt.cs`, the `Spec` of each weapon |
| Where a hand holds | `Editor/WeaponArt.cs`, `RightOnGrip` / `LeftAround` / `Grip` |
| Reload movement | `Scripts/Weapons/WeaponRig.cs` |
| Steps, body distance behind the eyes | Player prefab > Body > `PlayerBody` |
| Brightness of what you hold | `Phase15PolishBuilder`, `ViewModelLight` |

Preview without playing: run `ModelPhotos.Hands` (pictures go to `Temp/Photos`).

**To swap a model:** put the `.glb` in `Art/Models/Source~`, change its entry in `Editor/ArtImporter.cs`, then run **Horror > Tools > Import Downloaded Models** and rebuild.

## Model credits
CC0 needs no credit. **CC BY 4.0 allows any use, including commercial, but the author must be credited.** All of them are in the credits at the end of the game: keep those lines if you publish it.

| Used for | Model | Author | Licence | Source |
|---|---|---|---|---|
| Pistol | Service Pistol | Mateusz Sadek | CC0 | polyhaven.com/a/service_pistol |
| Pipe | Modular Industrial Pipes 01 | Jorge Camacho | CC0 | polyhaven.com/a/modular_industrial_pipes_01 |
| Shotgun | Classic Shotgun - Remington M31 | minghau | CC BY 4.0 | sketchfab.com/3d-models/9f64764395c54cc7a67fd8a29b9dbabf |
| Revolver | Smith & Wesson Revolver | meesjevanhout | CC BY 4.0 | sketchfab.com/3d-models/66f185b995bb4bb59fe05668835edb2b |
| SMG | UZI | creationwasteland | CC BY 4.0 | sketchfab.com/3d-models/fde60adc8aff4c61b6a8bea1f9e0743f |
| Flare gun | Flare Gun | soidev | CC BY 4.0 | sketchfab.com/3d-models/ca3695b7ecaf4e35a8b3f2e1ffb84c2c |
| Fire axe | Fire Axe | kegor | CC BY 4.0 | sketchfab.com/3d-models/d1fc9213f66c4440ad16b2e2862e2b09 |
| Arms | FP Arms | bumstrum | CC BY 4.0 | sketchfab.com/3d-models/8416c380544949bb9b224278819cbe6b |
| Body | Army soldier Character | joneborden123 | CC BY 4.0 | sketchfab.com/3d-models/cc995450452744ec8f852d8bf5f335d6 |

The Sketchfab models came through Objaverse, a public research collection that records each model's licence. Changes made: scaled, split into moving parts, re-rigged and recoloured. Before selling the game, open each link once to confirm its licence, and consider the brand names and logos on some of the guns.
