# Phase 10 – More Weapons

Four new weapons are hidden in the facility. Each starts locked and is unlocked when you find it
(look at it and press **E**). Keys **1–7** or the mouse wheel switch weapons. A slot bar above
the ammo counter shows what you own: the equipped weapon is bright, and an empty one is red.

| Key | Weapon | Ammo | What it's for | Where it is |
|---|---|---|---|---|
| 1 | Pistol | Pistol | (as before) | start |
| 2 | Shotgun | Shells | (as before) | start |
| 3 | Pipe | – | (as before) | start |
| **4** | **Revolver** | Magnum (carry 24) | 80 damage. The bullet **passes through one creature into the next** at 65% damage. Slow and loud. | Security office desk, past the keycard door |
| **5** | **SMG** | SMG (carry 150) | Full-auto, 11 rounds a second, low damage per bullet. Burns ammo fast. | Supply crate in the side room's back corner, past the sleeping Crawler |
| **6** | **Flare Gun** | Flares (carry 8) | Fires a burning flare that **sticks where it lands and lights the area red for 25 s**. A direct hit **sets a creature on fire** (30 hit damage plus about 54 burn damage). Up to 3 flares burn at once. | On the crate in the first corridor stretch |
| **7** | **Fire Axe** | – | 75 damage per swing, slow wind-up. Headshots still count. | Red wall mount on the corridor's right wall |

There are also new ammo boxes. You walk over them to pick them up:
- Flares by the side-room door.
- Magnum rounds in the office (by the locker) and after the vent.
- SMG rounds after the vent and near the lift.

## New and changed files

```
Assets/_Project/
├── Scripts/Weapons/
│   ├── AmmoType.cs          + Magnum, Smg, Flare
│   ├── WeaponData.cs        + Projectile kind, penetration, projectile prefab/speed
│   ├── RangedWeapon.cs      + piercing bullets, projectile launch (aims at the crosshair)
│   ├── WeaponController.cs  aiming/shot sounds for every gun; Unlock() reports success
│   ├── Projectile.cs        NEW – base for launched projectiles
│   └── FlareProjectile.cs   NEW – flight, sticking, flickering red light, burn on hit, max 3 at once
├── Scripts/Combat/BurnEffect.cs        NEW – damage over time (on fire)
├── Scripts/Interaction/WeaponPickup.cs NEW – E to take a weapon (+ spare ammo)
├── Scripts/UI/WeaponSlotsHUD.cs        NEW – slot bar above the ammo counter
├── Scripts/UI/AmmoHUD.cs               the flare gun's 1-round magazine only turns red when empty
├── Scripts/Player/PlayerInputHandler.cs  weapon keys 1-7
├── Scripts/Lighting/EmissiveSync.cs    fix: no errors if scripts reload during Play
├── Settings/Weapons/  Revolver, Smg, FlareGun, FireAxe .asset   (tune stats here)
├── Prefabs/Weapons/Flare.prefab
├── Prefabs/Pickups/   Ammo_Magnum, Ammo_Smg, Ammo_Flares .prefab
└── Editor/Phase10WeaponBuilder.cs      menu: Horror > Build Phase 10 Weapons
```

The weapon sounds are synthesised the same way as before (`Audio/Generated/Weapons/`). Phase 13 will overhaul all the sounds.

## Steps

1. **Stop Play mode.** The builders now refuse to run while the game is playing.
2. Menu **Horror > Build Phase 10 Weapons**. It runs Phases 6–9 first, so it takes a minute.
3. Click **OK** on the dialog. The MainMenu scene is open.
4. Press **Play** and start a **New Game**. Old saves still load, but they come from before these weapons existed.

## Test checklist

- [ ] The Console shows `[Phase 10] Weapons built: Revolver, SMG, Flare Gun, Fire Axe.` and no red errors.
- [ ] At the start, the slot bar shows `1 PISTOL  2 SHOTGUN  3 PIPE` only.
- [ ] **Flare gun** (crate near the start): `[E] Take Flare Gun` equips it. A fired flare flies in a slight arc, sticks, and lights the corridor red with flicker, sparks, smoke and a hiss. It slowly dies out after about 25 s.
- [ ] Hitting a monster with a flare sets it burning: its health keeps dropping for a few seconds, and the flare rides along stuck in it.
- [ ] A 4th flare puts out the oldest of three.
- [ ] **Fire axe** (red wall mount): heavy, slow swing, and two or three hits kill the Crawler.
- [ ] **Revolver** (office desk): big kick and loud. With two monsters lined up, one shot hits both.
- [ ] **SMG** (side room crate): full-auto while held, and empties a 30-round magazine fast.
- [ ] Aiming (right mouse) zooms in with every gun.
- [ ] Ammo boxes add to the right weapon's reserve, and a full reserve leaves the box there.
- [ ] Keys 4–7 do nothing for weapons you haven't found yet.
- [ ] Save, quit to the menu, and load. The weapons you found are still yours, and their pickups are gone.
- [ ] Die and restart from a checkpoint. You keep the weapons you had at that checkpoint.
