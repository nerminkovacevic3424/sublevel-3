# Phase 27 – The Warden, the weapons and the hands (24 December 2026)

Everything here was made in Blender 5.2.6 (in `D:\HorrorShooter\Tools\Blender`).

## The Warden
- Now a giant **mutant soldier**: 2.8 m upright, armour plates over the shoulders, a mouth from throat to belly, chains, claws, red eyes behind the night vision goggles, and his keys on the belt.
- He is taller than the doors, so he **ducks under every door frame**.
- He runs low and heavy (`HeavyStep` on his prefab: `keep` is how much he leaves the ground).
- His long arms reach further (2.7 m instead of 1.9 m), so keep more distance. He still can't be killed.

## Weapons
All eight have been remade from the old ones: real edges, engraving, worn steel, scratches, dirt.

| Weapon | New |
|---|---|
| Pistol | Engraving, wood grain, lanyard ring |
| Shotgun | Five shells on the side, leather on the stock, tape on the pump |
| Revolver | Cartridges in the cylinder, tape on the grip |
| SMG | Cloth round the front, taped magazine |
| Assault rifle | Two magazines taped together, laser box, cord on the grip |
| Flare gun | Scuffed red paint, tape on the barrel |
| Fire axe | Ground edge, blood, cloth under the head |
| Pipe | Barbed wire, a nut on the end, cloth handle |

Damage, ammo and sights are the same. The shells and magazines on the guns are decoration.

## Hands and clothes
- Hands: nails with dirt under them, knuckle folds, veins, hairs, small cuts. Still bare, no gloves.
- Jacket: folds, woven cloth, wear. Jeans and shoes got the same treatment.

## How he holds the guns
- Pistol, revolver, flare gun: a real two-handed hold. The left fingers wrap over the right ones, thumbs forward.
- Shotgun, SMG, rifle: the right elbow stands out, so the arm no longer goes through the stock.

## Change something yourself
| What | Edit | Run in Git Bash | Then |
|---|---|---|---|
| Warden | `Tools/Mutants/recipes.py` | `bash make.sh Warden`, `bash install.sh Warden` | Build Phase 27 |
| A gun | `Tools/Weapons/forge.py` | `bash forge.sh Pistol` | copy `Out/Pistol.glb` to `Assets/_Project/Art/Models/Source~/Made`, Horror > Tools > Import Downloaded Models, Build Phase 27 |
| Hands, clothes | `Tools/Player/skin.py` | `bash make.sh Arms Body` | copy both from `Out` to `Assets/_Project/Art/Models/Source~`, Import Downloaded Models, Build Phase 27 |
| A grip | `Editor/WeaponArt.cs` | | Build Phase 27 |

Run each script in its own folder. **Build Phase 27** is in the Horror menu. Every finished gun has a `.blend` file in `Tools/Weapons/Out` that you can open in Blender.

## Checklist
- [ ] Pick up the pistol in the forest: two separate hands, easy to see.
- [ ] Every weapon: at the hip, aiming, reloading.
- [ ] Axe and pipe: swing.
- [ ] Look down: jacket, jeans, shoes.
- [ ] The Ward: the lift falls, the giant soldier takes your guns.
- [ ] Let him follow you through a door: he ducks.
- [ ] Both chases in the Ward: hard, but you can get away.
- [ ] Continue your old save.
