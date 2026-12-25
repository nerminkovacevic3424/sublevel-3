# Phase 20 – Quick combat fixes

Built into **Horror > Build Phase 19 (Everything)**; there is no separate menu entry. It has already been run for you.

## What changed
- **Aiming:** guns are held a little further from the eye and the elbows drop down and out, so the glove and sleeves cover less of the view.
- **Empty shells:** they fly out, bounce, clink and stay on the floor for 25 seconds. Pistol and SMG throw one per shot, the shotgun when it is pumped, the revolver and flare gun when they are opened to reload. The oldest disappear first when there are many.
- **Pipe and axe:** different sounds on concrete, metal, wood, water and flesh. 128 untagged crates, tables, lockers and doors now count as wood or metal, which also gives metal ones sparks when shot.
- **Level 3:** monsters can cross the electrified water without dying. It still hurts you.
- **Bug found on the way:** monsters' arms and legs were solid to the player and could shove you around, in one test even through the floor. Monsters now only push you gently sideways, and you still cannot walk through them. If you ever do end up below the level, you are put back where you last stood.

## Test checklist
1. Aim with every gun: the sights are on the crosshair and both sides of the view are open.
2. Fire the pistol and SMG and look at the floor. Fire the shotgun and watch the pump. Reload the revolver after a few shots.
3. Hit a wall, a crate, a metal door and water with the pipe, then with the axe.
4. Level 3: let a monster chase you around the live water.
5. Let two monsters corner you: you stay on your feet and on the floor.

## Tuning
| What | Where |
|---|---|
| Distance when aiming | `aimPull` of each weapon in `Editor/WeaponArt.cs` (more negative = further away) |
| Elbows when aiming | `Aim Shoulders` on `ViewArms` |
| Where, when and how fast shells come out | `Editor/CasingBuilder.cs` |
| Hit sounds | `Editor/WeaponSounds.cs` (raise `Version` afterwards) |
| Which materials count as wood or metal | `Editor/SurfaceTags.cs` |
| Whether a hazard hurts monsters | `Hurts Monsters` on `DamageZone` |
