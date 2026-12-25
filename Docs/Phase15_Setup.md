# Phase 15 – Weapons, HUD and pickups

Run **Horror > Build Phase 15 Polish**. It runs Phases 6–14 first, then rebuilds the first-person weapons, the HUD and every pickup.

## What changed
### Weapons (first person)
- **New models:**
  - Pistol: slide serrations, tritium sights.
  - Shotgun: wooden pump and stock, side-saddle shells.
  - Revolver: six-chamber cylinder and wooden grip.
  - SMG: shroud, magazine, folded stock.
  - Flare gun: orange.
  - Pipe: taped grip.
  - Fire axe: red head and a steel edge.
- **Hands:** gloved hands and jacket sleeves hold every weapon. Pistols are held two-handed, the shotgun by its pump, the SMG by its foregrip.
- **Lighting:** a soft light near the camera keeps the weapon readable in dark rooms. Before this, the guns were nearly black.
- **New animation** (`WeaponSway`):
  - Look sway, a walking bob, a lowered sprint pose, a landing dip and slow breathing.
  - Right-click aims down the sights.
  - The reload has a proper tilt, magazine slap and settle, and the weapon tilts as it is raised.
- **Monsters:** fixed the attack animation playing at up to 3x speed (it looked spasmodic). It now starts the clip near the hit frame.

### HUD
- **Bottom left:** icons with bars and numbers.
  - Heart = health (pulses below 30 %).
  - Eye = fear.
  - Battery = flashlight (pulses below 20 %).
  - Medkit count.
- **Bottom right:**
  - The weapon name and a big magazine count, with the reserve beside it.
  - An icon for the ammo type: pistol rounds, shells, magnum, SMG mag or flare.
- **Weapon menu:** a card per weapon, each with its silhouette, slot number and ammo.
  - The current card lifts and glows red.
  - Weapons you don't have yet are dimmed.
  - The menu fades back after a few seconds.

### Pickups
- **Own models:** every pickup has its own look, so you can tell them apart at a glance:

  | Pickup | Look |
  |---|---|
  | Pistol ammo | Yellow box with bullets |
  | Shotgun shells | Red box with shells |
  | Magnum rounds | Blue box |
  | SMG ammo | Two magazines |
  | Flares | Orange flare sticks |
  | Batteries | Two gold-top cells |
  | Medkit | White case with a red cross |

- **Name tags:** a floating icon + name tag (for example "SHOTGUN SHELLS x6") fades in within 7 m and faces you. The item slowly turns and bobs.
- **Level items:** fuses, keys, keycards, notes and weapon pickups lying in the levels have tags too.

## New scripts
| Script | Does |
|---|---|
| `WeaponSway` | View-model sway, bob, sprint pose, landing, breathing and aiming. |
| `WeaponMenuHUD` | The weapon card selector. |
| `PickupLabel` | Distance-faded billboard tag with spin and bob. |
| `IconPainter` (editor) | Generates the HUD icons and the weapon silhouettes. |
| `ViewModelKit` (editor) | Builds the weapon models and hands. |

## Test checklist
- [ ] Each weapon (keys 1–7) shows its new model held by gloved hands, and it is visible in dark rooms.
- [ ] Moving the mouse sways the weapon, walking bobs it, sprinting lowers it, landing a jump dips it.
- [ ] Holding right-click brings a gun up to the sights.
- [ ] The reload animation tilts, slaps and returns. Raising a weapon swings it in.
- [ ] The HUD shows heart/eye/battery icons with numbers and a medkit count. Low health pulses.
- [ ] The ammo panel shows the magazine count, the reserve and the right ammo icon for each gun.
- [ ] The weapon menu highlights the current weapon, dims weapons you lack and fades after a few seconds.
- [ ] Each pickup type looks different and shows its name tag when you get close. The tag disappears at a distance.
- [ ] Fuses, keys, notes and weapon pickups in the levels show tags.
- [ ] Monster attacks look natural (no frantic speed-up).
