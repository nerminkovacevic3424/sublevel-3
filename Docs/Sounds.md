# Sounds

## One-click setup
**Assets → Horror → Generate Sounds** (also under **Horror** / **Tools → Horror**).

It synthesises placeholder sounds into `Assets/_Project/Audio/Generated/` and puts them into every **empty** sound slot. Slots that already hold a clip are never changed, so your own sounds are safe.

Run it last, after the phase builders. Re-running the Phase 1 builder rebuilds the Player and clears its breathing slot. Run Generate Sounds again afterwards to fill it back in.

## What you get
| Where | Sounds |
|---|---|
| Footsteps (`Settings/FootstepLibrary`) | 4 steps + 1 landing each for concrete, metal grate, water |
| Breathing (Player → Audio_Breathing) | Ragged breathing loop when stamina runs low |
| Flashlight (`Settings/FlashlightSettings`) | On, off, empty click, battery dying |
| Pistol (`Settings/Weapons/Pistol`) | 3 shots, dry fire, mag out, mag in + slide, equip |
| Shotgun | 2 shots, dry fire, reload start, shell insert, pump, equip |
| Pipe | 2 swings, hit wall (clang), hit flesh, equip |
| Bullet impacts (`Prefabs/Effects/Impact_*`) | Concrete crack, metal ricochet, water splash, flesh. 3D, so they come from where the bullet lands |
| Pickups | Battery, ammo rattle, medkit |
| Scene | `Ambience`: low facility hum with a distant metal groan. Each lamp: electrical buzz (3D) |
| Phase 3 (already there) | Heartbeat, whispers, hurt, medkit use, death |

## Using your own sounds
- Drag a clip onto the slot in the Inspector. That slot is then left alone by the generator.
- To regenerate one sound, delete its file in `Audio/Generated` and run Generate Sounds again. A slot that still points at the deleted file becomes empty, so it gets refilled.
- Volumes: footsteps per surface in `FootstepLibrary`, weapons with **Volume** on each WeaponData, impacts with the AudioSource on each impact prefab, ambience and lamp buzz on their AudioSources in the scene.

## Test checklist
- [ ] Walk on concrete, then the metal grate, then the water: each step sounds different. Jump off the ledge for a landing.
- [ ] Sprint until out of stamina: heavy breathing fades in, then fades out as you recover.
- [ ] F: click on, click off. Let the battery die: a falling whine.
- [ ] Pistol: shots echo down the corridor. Empty magazine gives a dry click. R: mag out, then mag in and slide.
- [ ] Shotgun: a heavier boom. R: a click per shell, then the pump.
- [ ] Pipe: whoosh on each swing, a clang on walls, a thud on dummies.
- [ ] Shoot concrete, metal, water and a dummy: each impact sounds different, and comes from where the bullet hit.
- [ ] Picking up a battery, ammo and a medkit each makes a sound.
- [ ] Standing still: a low hum in the background, and a buzz that gets louder near each lamp.
