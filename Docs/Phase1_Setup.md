# Phase 1 – Player controller and atmosphere: Editor setup

## Quick way: one-click builder
In Unity, run **Horror → Build Phase 1 Test Scene** from the menu bar. It does everything below automatically:
- creates the folders, the `Concrete`/`Metal`/`Water` tags and the `Player` layer,
- creates the settings assets, the post-processing profile and the materials,
- turns on HDR, soft shadows and flashlight shadows in the URP asset,
- builds `Scenes/Phase1_Test` (corridor, vent, ledge, lights, batteries) and the wired `Player` prefab with HUD bars.

Audio isn't included. Drop clips into:
- `Assets/_Project/Audio/Footsteps/Concrete`, `/Metal`, `/Water` (4–6 steps each)
- `Assets/_Project/Audio/Player/Breathing` (one loop)
- `Assets/_Project/Audio/Player/Flashlight` (names containing `on`, `off`, `empty`, `dead`)

Then run the builder again: it assigns them and keeps your settings tweaks.

The manual steps below explain what the builder sets up, in case you want to change or rebuild something by hand.

## 0. Project
1. Unity Hub → **New project** → template **Universal 3D** (URP), Unity 6.
2. Drag the `Assets/_Project` folder from this game folder into the Unity **Project** window (or into the new project's `Assets` folder in Explorer).
3. **Window → Package Manager**: make sure **Input System** is installed.
4. **Edit → Project Settings → Player → Other Settings → Active Input Handling** = `Input System Package (New)` (or `Both`). Unity restarts.

## 1. Folder structure
```
Assets/_Project/
  Scripts/
    Player/       PlayerSettings, PlayerInputHandler, PlayerMotor, PlayerStamina,
                  PlayerLook, HeadBob, PlayerBreathing, PlayerFootsteps
    Flashlight/   FlashlightSettings, Flashlight, BatteryPickup
    Surfaces/     SurfaceType, SurfaceIdentifier, FootstepLibrary
    Environment/  AtmosphereSettings, AtmosphereController
    UI/           MeterBarUI
  Settings/       (create: ScriptableObject assets + Volume profile)
  Audio/
    Footsteps/Concrete, Footsteps/Metal, Footsteps/Water
    Player/       (breathing loop, flashlight clicks, battery pickup)
  Prefabs/        (Player, BatteryPickup)
  Scenes/         Phase1_Test.unity
```
Create the empty `Settings`, `Audio`, `Prefabs`, `Scenes` folders in the Project window.

## 2. Tags and layers
**Edit → Project Settings → Tags and Layers**
- Tags: add `Concrete`, `Metal`, `Water` (`Player` already exists).
- Layers: add `Player` (e.g. layer 6).

## 3. Settings assets (in `Settings/`)
Right-click → **Create → Horror →**
- **Player Settings** → `PlayerSettings`
- **Flashlight Settings** → `FlashlightSettings` (assign the click clips)
- **Footstep Library** → `FootstepLibrary`
  - Default Surface: Concrete
  - Surfaces: 3 entries (Concrete, Metal, Water), each with 4–6 footstep clips and optionally 1–2 landing clips. Volume 0.6–0.8.
  - Material Mappings (optional): Physics Material → surface.
- **Atmosphere Settings** → `AtmosphereSettings` (defaults are a good start)

The defaults in code are tuned values; tweak them in the Inspector.

## 4. Player hierarchy
```
Player                (tag Player, layer Player, position at floor level)
 └ CameraRoot         (empty, local pos 0, 1.62, 0)
    └ PlayerCamera    (Camera + AudioListener, local pos 0,0,0)
       └ Flashlight   (Spot Light, local pos 0.25, -0.2, 0.3)
```
Delete the default **Main Camera** from the scene (or move its components here) so there is only one AudioListener. Tag PlayerCamera `MainCamera`.

When Unity asks "change children's layer too?", choose **Yes**.

### Player (root)
| Component | Settings |
|---|---|
| Character Controller | Height 1.8, Radius 0.35, Center (0, 0.9, 0), Step Offset 0.3, Slope Limit 45, Skin Width 0.05 |
| PlayerInputHandler | – |
| PlayerStamina | Settings = PlayerSettings. On Stamina Changed → StaminaBar → MeterBarUI.SetValue (Dynamic float) |
| PlayerMotor | Settings, Camera Root = CameraRoot, Ground Mask = Everything **except Player**, Crouch Is Toggle = off |
| PlayerLook | Settings, Input = Player, Yaw Target = Player, Pitch Target = CameraRoot |
| PlayerFootsteps | Settings, Library = FootstepLibrary, Motor = Player, Ground Mask = Everything except Player |
| Audio Source #1 (for footsteps) | Play On Awake off, Spatial Blend 0 |

**Breathing goes on a child object**, because `PlayerFootsteps` and `PlayerBreathing` each use `GetComponent<AudioSource>()` and would share one source. Create a child `Audio_Breathing` under Player with an **Audio Source** + **PlayerBreathing** (Settings = PlayerSettings, Stamina = Player, Breathing Loop = your clip).

### CameraRoot
Empty transform. PlayerMotor moves it down when crouching; PlayerLook tilts it.

### PlayerCamera
| Component | Settings |
|---|---|
| Camera | Field of View 70, Near clip 0.05, **Rendering → Post Processing: on**, Anti-aliasing SMAA |
| Audio Listener | – |
| HeadBob | Settings, Motor = Player |

### Flashlight
| Component | Settings |
|---|---|
| Light | Type Spot, Mode **Realtime**, Shadow Type **Soft Shadows** (beam/angles/colour are set from FlashlightSettings at runtime) |
| Audio Source | Play On Awake off, Spatial Blend 0 |
| Flashlight | Settings, Input = Player, Audio Source = this, Start On off. On Battery Changed → BatteryBar → MeterBarUI.SetValue |

Optional "fake volumetric" beam: add a child **Particle System** of slow dust motes (Shape Cone 25°, Start Speed 0.05, Start Size 0.01–0.03, Max Particles 150, Simulation Space World, unlit additive material, very low alpha). The beam picks out floating dust, which reads as volume very cheaply.

Save **Player** as a prefab in `Prefabs/`.

## 5. Stamina and battery bars (temporary HUD; replaced by the full HUD in Phase 6)
1. **GameObject → UI → Canvas** (Screen Space – Overlay, Canvas Scaler: Scale With Screen Size 1920×1080).
2. Under it, create `StaminaBar`: add **CanvasGroup** + **MeterBarUI**.
   - Child `Background`: Image, black at 50% alpha, 220×6, anchored bottom-centre, Y 60.
   - Child `Fill`: Image (any white sprite, e.g. *UISprite*), **Image Type Filled, Fill Method Horizontal, Origin Left**, colour pale grey.
   - MeterBarUI → Fill = Fill, Hide When Full on.
3. Duplicate as `BatteryBar` (bottom-left, warm yellow fill, Hide When Full **off**).
4. Hook the UnityEvents from PlayerStamina and Flashlight to these bars (see tables above): click **+**, drag the bar object, choose **MeterBarUI → SetValue** under *Dynamic float*.

## 6. Battery pickup
1. Create a small Cube (0.08 × 0.15 × 0.08) or battery model named `BatteryPickup`.
2. Keep its Box Collider, tick **Is Trigger** (BatteryPickup does this on add), maybe scale the collider up for easier pickup.
3. Add **BatteryPickup**: Charge Amount 35, pickup clip.
4. Optional: a tiny Point Light (range 0.6, intensity 0.3, dim green) so it can be spotted in the dark.
5. Save as prefab.

## 7. Surfaces for footsteps (pick any; priority order)
1. **SurfaceIdentifier** component on the floor object (or its parent room).
2. A **Physics Material** on the collider that is listed in FootstepLibrary → Material Mappings.
3. The collider's **tag**: `Concrete`, `Metal`, `Water`.
Anything else uses the library's default surface (Concrete).
For shallow water use a solid floor collider tagged `Water` (triggers are ignored by the footstep ray).

## 8. Horror lighting (URP)
### URP asset (Project Settings → Graphics → the URP asset in use, e.g. `PC_RPAsset`)
- HDR: on
- Lighting → Additional Lights: Per Pixel, **Cast Shadows: on**, Shadow Resolution 1024–2048 (so the flashlight casts shadows)
- Shadows → Soft Shadows: on, Max Distance ~30
- Renderer (`PC_Renderer`): Rendering Path **Forward+** (lots of small lights are fine)

### Lighting window (Window → Rendering → Lighting → Environment)
- Skybox Material: **None**
- Environment Lighting Source: **Color** (the AtmosphereController sets the colour)
- Environment Reflections Intensity Multiplier: set by AtmosphereController
- Remove / disable the default **Directional Light** – we're underground.

Create an empty `_Atmosphere` object, add **AtmosphereController**, assign AtmosphereSettings. The scene goes dark immediately.

### Fog
URP in Unity 6 does **not** have built-in volumetric fog (that's an HDRP feature). This phase uses:
- Exponential-squared distance fog from AtmosphereController (dark corridors fade into black),
- Dust particles in the flashlight beam (section 4),
- Optional low-lying fog: a few large, slow, dark Particle System "fog cards" near floors.
If you later want true volumetric light shafts, add a URP volumetric fog package from the Asset Store; nothing in the scripts depends on it.

### Post-processing
1. **GameObject → Volume → Global Volume**, name `PostFX`. Profile: **New**, save as `Settings/HorrorVolumeProfile`.
2. **Add Override** for each:

| Override | Values |
|---|---|
| Tonemapping | Mode ACES |
| Color Adjustments | Post Exposure **-0.8**, Contrast 15, Color Filter #D2DCD8 (cold), Saturation -35 |
| Film Grain | Type Medium 3, Intensity 0.35, Response 0.8 |
| Vignette | Color black, Intensity 0.42, Smoothness 0.45 |
| Chromatic Aberration | Intensity 0.15 |
| Bloom | Threshold 1.1, Intensity 0.35, Scatter 0.6 |

(Fear/damage effects in Phase 3 will push vignette and aberration further at runtime.)

### Practical lights
A few dim, warm or sickly-green Point/Spot lights (intensity low, range 4–6, shadows off on most) to give islands of light between dark stretches.

## 9. Test scene
`Scenes/Phase1_Test`: a corridor made from cubes (floor, walls, ceiling) with:
- a concrete section, a metal grate section (tag `Metal`), a puddle section (tag `Water`),
- a low vent/crawlspace (ceiling at 1.2 m) to test crouch headroom,
- a 1.5 m ledge to test landing sounds,
- 2–3 BatteryPickups.
Every floor/wall cube must **not** be on the Player layer.
