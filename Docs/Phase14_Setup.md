# Phase 14 – Menus and loading screen

Run **Horror > Build Phase 14 Menus**. It runs Phases 6–13 first, then restyles the main menu scene and every in-game menu.

## What changed
- **Main menu:**
  - The camera drifts slowly down the corridor.
  - Neon "SUBLEVEL 3" title that flickers now and then.
  - Dark vignette and a side shade behind the buttons.
  - A Stalker stands at the far end of the corridor, lit by a red rim light.
  - Menu music plays.
- **Buttons:** a red accent bar grows and the label slides on hover, with a soft tick sound. Mouse hover also selects them for keyboard or gamepad.
- **Restyled panels:** sliders, toggles and panels (pause, settings, death, ending, inventory, notes) all share the same dark style.
- **Loading screen** (`SceneLoader`): every scene change shows the title, a progress bar and a random survival tip. After the scene loads it warms up the shaders, which removes most of the first-time hitches (the "graphics needed time to load" issue).

## Test checklist
- [ ] Main menu: the camera drifts, the title flickers, the Stalker is visible at the end of the corridor, and music plays.
- [ ] Hovering a button shows the red bar and plays the tick. Arrow keys or a gamepad also move between buttons.
- [ ] New Game / Continue show the loading screen with a tip. Gameplay then starts without big stutters.
- [ ] Pause, Settings, the death screen and the ending all use the new style. Sliders and toggles still work.
- [ ] Quitting to the menu from pause also shows the loading screen.
