# Phase 4: Enemy AI

## Setup (one click)
1. Stop Play mode.
2. **Assets → Horror → Build Phase 4 Enemies** (also under **Horror** and **Tools → Horror**). If Unity asks to save the scene, click **Save**.
3. Press **Play**.

The builder:
- creates the stats assets `Settings/Enemies/Crawler.asset` and `Stalker.asset` (kept on re-runs, so your tuning survives)
- builds `Prefabs/Enemies/Crawler.prefab` and `Stalker.prefab` (rebuilt on each run)
- adds `PlayerTarget` and `PlayerNoiseEmitter` to the Player
- opens a doorway on the left of the water section into a new dark **side room** with crates, a table, a shelf and a red emergency lamp
- adds a runtime NavMesh, a sleeping Crawler in the side room, and a Stalker patrolling from the far end
- generates the enemy sounds

Build order is now **Phase 1 → 2 → 3 → 4 → Generate Sounds**. If you re-run an earlier builder, run the later ones again afterwards.

## Folder structure (new in this phase)
```
Assets/_Project/
  Scripts/AI/
    EnemyData.cs              stats per enemy type (ScriptableObject)
    EnemyBrain.cs             state machine host, movement helpers, damage and death
    EnemyAudio.cs             3D voice and footsteps
    EnemyBody.cs              procedural animation (no Animator needed)
    EnemyRagdoll.cs           jointed limbs go limp on death
    States/                   EnemyState (base), Idle, Wander, Investigate, Chase, Attack, Search, Stagger
    Perception/               EnemyPerception (sight and hearing), PlayerTarget
    Noise/                    NoiseSystem, NoiseEvent, NoiseKind, INoiseListener, PlayerNoiseEmitter
    Navigation/RuntimeNavMesh.cs
  Scripts/Combat/Hitbox.cs    per-limb damage multiplier (headshots)
  Editor/Phase4EnemyBuilder.cs
  Settings/Enemies/           Crawler.asset, Stalker.asset
  Prefabs/Enemies/            Crawler.prefab, Stalker.prefab
  Audio/Generated/Enemies/    generated enemy sounds
```

## How it works
- **State machine.** Idle → Wander (patrol points or random spots) → Investigate (a noise or a glimpse) → Chase → Attack → Search (after losing you) → back to Wander. **Stagger** happens when a single hit is big enough. Each state is its own small class.
- **Sight.** Checked about 7 times a second, using a vision cone and a line-of-sight check. Its range shrinks when you're in the dark (it uses Phase 3's light measurement) or crouching. It grows when your flashlight is on. Shining the light in an enemy's face gets noticed even from outside its cone. Seeing you builds **awareness**, faster up close. At about 0.3 it comes to look; at 1 it chases.
- **Hearing.** Footsteps, landings and weapons send noise events. A step on concrete carries 6 m when walking; crouching carries about 35% of that, sprinting about 130%. Metal grates make it ×1.6 and water ×1.35. Gunshots use each weapon's noise radius (pistol 25 m, shotgun 40 m). Walls halve what an enemy hears. Loud noises make it run to investigate.
- **Chase.** Keeps tracking you for a moment after losing sight, so it follows you round corners. Then it goes to your last known position and starts searching.
- **Attack.** Winds up, then hits only if you're still in reach and in front of it, so backing off in time dodges the hit.
- **Damage.** Getting shot alerts it to your position immediately. Hitboxes: head ×2.5 for the Stalker and ×2 for the Crawler; limbs ×0.75–0.8.
- **Death.** The limbs become a ragdoll, thrown by the killing shot. Corpses don't block the player.
- **Fear.** Each enemy is a fear source (Phase 3). Fear doubles while it is chasing you.

| | Crawler | Stalker |
|---|---|---|
| Health | 60 | 200 |
| Sight | 5 m (+8 m if your flashlight is on) | 14 m (+6 m if your flashlight is on) |
| Hearing | ×1.6 | ×0.9 |
| Speed (walk / run) | 1.4 / 4.3 | 1.1 / 4.4. While you look straight at it, it moves at 30% speed. |
| Attack | 12 damage with a lunge, quick | 30 damage, slow windup |
| Behaviour | Sleeps until disturbed, then hunts by sound | Patrols, sees far, rushes when you look away |

## Tuning
- Select `Settings/Enemies/Crawler` or `Stalker`. Every value has a tooltip, and changes apply the next time you press Play.
- Noise radii: on the Player, **PlayerNoiseEmitter** (step radius and surface multipliers). Weapons: **Noise Radius** on each WeaponData asset.
- To make an enemy dormant or a patroller: on the scene instance, set the **EnemyBrain** fields **Wanders** and **Patrol Points**.
- NavMesh area: select `Phase4_Content/NavMesh (runtime)` to see its box. If you extend the level outside the box, make the box bigger.

## Debugging
- In Play mode, the **Scene view** shows each enemy's state and awareness above its head, for example `Chase 1.00`.
- Select an enemy to see its vision cone and its proximity sphere. A magenta sphere marks where it last saw you.
- Noises appear in the Scene view as circles for 1 second: yellow for steps, red for gunshots.

## Test checklist
- [ ] Unity's Console has no errors in Play mode, and neither enemy logs "no NavMesh nearby".
- [ ] Walk quietly on concrete past the side-room doorway. Then sprint across the water or the metal floor. The sleeping Crawler wakes (chittering) and comes to investigate.
- [ ] Crouch-walk (C) through the same area: the Crawler often doesn't hear you.
- [ ] Fire the pistol anywhere in the first half of the corridor: the Crawler runs towards the shot.
- [ ] When it sees you, it screeches and chases. It follows you around the doorway corner.
- [ ] Back away just as it lunges: the hit misses. Stand still: you take damage, the screen shakes and the red edges show.
- [ ] Break line of sight and stay away: after about 3 s it searches near where it lost you, then settles down.
- [ ] Shoot it: it flinches. A pistol hit staggers it back. A headshot does more damage.
- [ ] Kill it: it falls as a ragdoll, thrown by the shot, and you can walk through the body.
- [ ] Walk towards the far end: the Stalker patrols through the vent (it squashes down) and into the side room.
- [ ] When the Stalker spots you, it roars and chases. Look straight at it and it slows to a crawl; turn away and it rushes you.
- [ ] Footsteps and voices come from the enemy's direction and fade with distance.
- [ ] Your fear rises when an enemy is near and rises faster while it chases you.
- [ ] Die: the enemies stop attacking. Respawn at a checkpoint: the enemies are reset.
