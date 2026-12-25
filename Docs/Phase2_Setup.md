# Phase 2 – Weapons and scarce ammo

## One-click setup
In Unity: **Assets → Horror → Build Phase 2 Weapons** (also under **Horror** / **Tools → Horror**).
It needs the Phase 1 scene and Player prefab. If you ever re-run the **Phase 1** builder, run the Phase 2 builder again afterwards (Phase 1 rebuilds the Player without weapons).

## Controls
| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Fire / swing | Left mouse | Right trigger |
| Aim (zoom, tighter spread, aim dot) | Right mouse | Left trigger |
| Reload | R | X / Square |
| Pistol / Shotgun / Pipe | 1 / 2 / 3 | Y / Triangle cycles |
| Cycle weapons | Mouse wheel | |

## New files
```
Assets/_Project/
  Scripts/
    Combat/     DamageInfo, IDamageable, TestTarget
    Pooling/    PooledEffect, EffectPool
    Weapons/    AmmoType, AmmoInventory, AmmoPickup, WeaponData, Weapon,
                RangedWeapon, MeleeWeapon, WeaponController, ImpactEffectLibrary
    UI/         AmmoHUD, CrosshairUI
  Editor/       Phase2WeaponBuilder
  Settings/
    Weapons/    Pistol, Shotgun, Pipe          ← weapon stats (WeaponData)
    ImpactEffectLibrary                        ← which effect/decal per surface
  Prefabs/
    Effects/    Impact_Concrete, Impact_Metal, Impact_Water, Impact_Flesh,
                Decal_BulletHole, Decal_Blood
    Pickups/    Ammo_Pistol, Ammo_Shells
  Textures/     FX_SoftDot, Decal_BloodSplat, Decal_BulletHole (generated)
  Audio/Weapons/Pistol, Shotgun, Pipe          ← drop sounds here
```
Changed: `PlayerInputHandler` (fire, aim, reload, weapon keys, scroll), `PlayerLook` (recoil), `PlayerSettings` (recoil snappiness/return).

## How it works
- **WeaponData** (one asset per weapon) holds every stat: damage, fire rate, range, damage falloff, magazine size, reload time, spread, recoil, muzzle flash, noise radius, sounds.
- **Pistol**: 8-round magazine, accurate. Reload swaps the whole magazine at the end, so interrupting it costs time but no ammo.
- **Shotgun**: 8 pellets with spread and falloff, 5 shells, loads one shell at a time. Firing with at least one shell loaded interrupts the reload.
- **Pipe**: no ammo. Short wind-up, then a sphere cast in front of the camera.
- Reloads are interrupted by switching weapons or sprinting. You can't fire while sprinting.
- **Recoil** kicks the camera up/sideways and drifts back; the gun model kicks too.
- **Muzzle flash** is a point light enabled for ~0.05 s, so each shot briefly lights the corridor.
- **Impacts** reuse the footstep surface rules: dust on concrete, sparks on metal, splash on water. Hits on bleeding targets spray blood and leave blood decals on the wall behind and the floor below.
- **Pooling**: all impacts and decals come from `EffectPool`. Each prefab's `Max Active` caps how many exist (60 bullet holes, 40 blood decals); the oldest is reused.
- **Ammo is scarce**: reserve starts at 16 pistol rounds and 4 shells (Player → AmmoInventory). Nothing refills by itself. Pickups that would go over the carry limit leave the rest in the box.
- **HUD**: weapon name and `loaded / reserve` in the bottom right. It shows when something changes, then fades. The aim dot only appears while aiming.
- **Noise**: every shot raises `WeaponController.NoiseEmitted` (position, radius) for the enemy hearing system in Phase 4.

## Weapon sound names
Put clips in `Audio/Weapons/<Pistol|Shotgun|Pipe>` named starting with:
`fire` (or `shot`/`swing`), `dry`, `reloadstart`, `insert`, `reloadend`, `equip`, `hitflesh`, `hitworld`.
Then run the Phase 2 builder again; it fills empty slots and keeps your stat changes.

## Tuning
- Weapon feel: `Settings/Weapons/*.asset`.
- Ammo you start with / can carry: Player prefab → **AmmoInventory**.
- Camera recoil recovery: `Settings/PlayerSettings` → Recoil.
- Pickup amounts: select a pickup in the scene → **AmmoPickup → Amount**.

## Test checklist
- [ ] Press Play: the pistol rises into view; HUD shows `Pistol` and `8 / 16`, then fades.
- [ ] Left click fires: muzzle flash lights the walls for a moment, camera kicks up and settles, gun kicks back.
- [ ] Bullet holes stay on concrete walls; metal (grate floor, steel plate) sparks; water splashes with no hole.
- [ ] Shooting a dummy sprays blood and leaves blood on the wall behind it and sometimes the floor. Kill it (3 pistol hits): it topples, then stands back up after ~4 s.
- [ ] The steel plate sparks instead of bleeding.
- [ ] Shooting crates pushes them.
- [ ] Right mouse zooms in, shows the aim dot and tightens spread.
- [ ] R reloads (`· reloading` in the HUD). Pressing 2/3 or sprinting during a pistol reload cancels it and keeps the old count.
- [ ] Shotgun (2): 3 shells loaded. Close range shreds, long range barely scratches. R loads shells one by one; left click mid-reload fires immediately.
- [ ] Pipe (3): swings with a wind-up, hits dummies and crates, no ammo shown, no bullet holes.
- [ ] Mouse wheel cycles weapons.
- [ ] Empty magazine: clicking does a dry fire; nothing reloads automatically.
- [ ] Ammo boxes (glowing) add reserve ammo; at the carry limit the box stays.
- [ ] Keep shooting one wall (pick up ammo or raise Start Amount temporarily): after 60 holes the oldest disappear (pooling cap).
