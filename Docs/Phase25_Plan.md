# Phase 25 build plan
Spec: Phase25_Design.md. Built in one session, no approval stops (user's standing wish). No git: each step ends with a
build and its autotest part. New objects live under their own roots, made by `Phase25Builder.Only()`, called after
`Phase22Builder.Only()`. Existing walls and rooms are never moved.

## Places
Ward at x 240, Drift at x 300 (map levels 5 and 6, added after the forest: saves count them).
Route: 4 -> Ward -> 5 -> Drift -> 6. `LiftRide_2to3` and `LiftRide_3to4` get new arrivals; `LiftRide_Ward` and
`LiftRide_Drift` arrive in the old cabs. Old saves standing in Sublevel 5 or 6 count the new places as passed
(`GameManager` regions by x).

## Tasks (each: code, build, test part)
1. Balance. `Difficulty` (Easy/Normal/Nightmare, saved in SaveData, default Normal); scaled pickups, damage taken, medkits;
   sprint 10 s; chooser in the main menu. Test `balance`.
2. Goggles (`NightVision`) and hunter (`EnemyData` locker checks, door time, unkillable; `KeyJingle`, `HunterVisit`,
   `ChaseRun`, `Squeeze`, `Confiscation`). Tests `goggles`, `warden`.
3. Ward: cell (dials 417) - generator (gauges) - charts on beds - records (chase A, squeeze) - surgery (lamps) -
   hall (chase B) - reception, guns back, lift. Tests `ward`, `wardrun`.
4. Drift: goggles - air ducts (router) - dynamite - blast (chase C) - bells (sequence) - wait for the lift (chase D).
   Test `drift`.
5. Forest radio (tuner), 12+ scares, bodies in all levels, Warden visits on 5 and 6. Tests `scares`, `bodies`.
6. Notes, tapes, voices, five cutscenes. Test `scenes`.
7. All old and new parts, old saves at every level, then the release build and installer.

## Most likely to hurt a player (each gets a test)
Dying in a chase must return to before it with the hunter gone; saving in the Ward must not lose the guns for good;
an old save in Sublevel 5/6 must not ask for Ward goals; a flat battery must not make the Drift impossible;
the Warden must not camp the only locker; no body may block a door or a monster.
