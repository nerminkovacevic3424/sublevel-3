# Phase 9 – Real Monsters (Mixamo)

The primitive "capsule" enemies are replaced by rigged, animated Mixamo monsters, and a third
enemy type – the **Brute** – joins the game.

## What changed

| Monster | Model | What it does |
|---|---|---|
| **Stalker** | Parasite L Starkie | Walks, runs, claws with its upper body while chasing, screams when it spots you, drops to a crawl inside the vent. Slows down while you look at it (as before). |
| **Crawler** | Skeleton Zombie | Crawls along the floor, lunges and bites. Its eyes and wounds glow faintly in the dark. |
| **Brute** (new) | Mutant | 450 HP, slow walk, heavy run, roars, punches for 45 damage. Sleeps until you restore the lift power, then comes for you. |

- **Hitboxes on the skeleton:** the head takes 2–2.5× damage; arms and legs take 0.8×.
- **Ragdoll deaths:** a killed monster's animation stops and the same bones go limp, so it falls where the shot pushes it.
- **Office scare:** the figure in the security office corner is now the Stalker model mid-scream.
- **Materials:** darker, wetter skin with normal maps, and glowing eyes.
- **Tuning:** stats are in `Assets/_Project/Settings/Enemies/<Type>.asset`. The Brute uses the Stalker's sounds until Phase 13.

## New and changed files

```
Assets/_Project/
├── Art/Monsters/                 (created by the builder)
│   ├── UpperBody.mask            upper-body layer mask (attacks/screams while running)
│   ├── Stalker/  *.fbx, Stalker.controller, Apparition.controller, Textures/, Materials/
│   ├── Crawler/  *.fbx, Crawler.controller, Textures/, Materials/
│   └── Brute/    *.fbx, Brute.controller, Textures/, Materials/
├── Prefabs/Enemies/Monsters/     Stalker.prefab, Crawler.prefab, Brute.prefab
├── Settings/Enemies/Brute.asset  Brute stats (new)
├── Scripts/AI/
│   ├── EnemyBodyBase.cs          NEW – what the AI asks of any body
│   ├── EnemyAnimatorBody.cs      NEW – drives the Animator (speed blend, attacks timed to damage, hits, screams, crawl)
│   ├── EnemyBody.cs              now derives from EnemyBodyBase (old procedural body, still works)
│   └── EnemyBrain.cs             body field is now EnemyBodyBase
└── Editor/Phase9MonsterBuilder.cs   menu: Horror > Build Phase 9 Monsters
```

The builder reads the Mixamo files from `D:\HorrorShooter\MixamoDownloads\`. Keep that folder.

## Steps

1. Open the project in Unity and wait for scripts to compile (the bottom-right spinner stops).
2. Menu **Horror > Build Phase 9 Monsters**. The first run imports about 55 MB of models, so it can take a minute or two.
3. Click **OK** on the dialog. The MainMenu scene is open.
4. Press **Play**.

> If you run an earlier phase builder again later, run the Phase 9 builder again afterwards. It runs Phases 6–8 itself.

## Test checklist

- [ ] The Console shows `[Phase 9] Monsters built: Stalker, Crawler, Brute.` and no red errors.
- [ ] **Crawler** (side room): it is a crawling skeletal creature, not a capsule. It crawls toward you and bites, and the bite hurts when its head snaps forward.
- [ ] **Stalker** (corridor patrol): it walks its patrol with a real walk cycle, screams when it notices you, and runs at you while clawing. It slows while you look at it.
- [ ] Stalker in the **vent**: it drops to a crawl and comes out the other side.
- [ ] **Headshots** kill noticeably faster than body shots.
- [ ] Small hits make it flinch; big hits make it stagger.
- [ ] Killing any monster drops it as a ragdoll, and the corpse stays (or disappears as set in its data).
- [ ] **Security office** corner scare: a real screaming figure appears for a moment.
- [ ] **Brute**: after you use the power console, a huge mutant roars near the lift and hunts you. Its punches hit hard, and it takes several reloads to drop.
- [ ] Save, then load, after the Brute has woken. It is still there and awake (it isn't reset to asleep).
- [ ] The frame rate is still smooth with all three monsters on screen (FPS counter in Settings).

Report anything odd: a monster sliding without moving its legs, one that's too big or small, one sinking into the floor, or poses that look broken.
