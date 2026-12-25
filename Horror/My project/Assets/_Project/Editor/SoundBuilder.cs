using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Healing;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Pooling;
using HorrorGame.Surfaces;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Menu Assets > Horror > Generate Sounds (also under Horror and Tools > Horror).
    /// Synthesises placeholder sounds for everything built so far and puts them into every
    /// EMPTY sound slot: footsteps and landings per surface, breathing, flashlight, pistol,
    /// shotgun, pipe, bullet impacts, pickups, plus a facility ambience and lamp buzz in the
    /// test scene. Slots that already hold a clip (e.g. your own sounds) are never changed.
    /// Files go to Assets/_Project/Audio/Generated; delete one and run again to regenerate it.
    /// Run after the phase builders (Phase 1 rebuilds the Player, which clears the breathing slot).
    /// </summary>
    public static class SoundBuilder
    {
        private const string Root = "Assets/_Project";
        private const string OutDir = Root + "/Audio/Generated";
        private const string SettingsDir = Root + "/Settings";
        private const string PrefabsDir = Root + "/Prefabs";
        private const string ScenePath = Root + "/Scenes/Phase1_Test.unity";


        [MenuItem("Horror/Generate Sounds", priority = 20)]
        [MenuItem("Tools/Horror/Generate Sounds", priority = 20)]
        [MenuItem("Assets/Horror/Generate Sounds", priority = 20)]
        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Sounds", "Run the Phase 1 builder first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            try
            {
                EditorUtility.DisplayProgressBar("Sounds", "Synthesising sounds...", 0.2f);
                WriteMissingFiles();
                EditorUtility.DisplayProgressBar("Sounds", "Assigning sounds...", 0.8f);

                int filled = 0;
                filled += AssignFootsteps();
                filled += AssignFlashlight();
                filled += AssignWeapons();
                filled += AssignPickups();
                filled += AssignImpacts();
                filled += AssignBreathing();
                filled += AssignEnemies();
                filled += BuildSceneAudio();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();

                Debug.Log($"[Sounds] Generated sounds in {OutDir}; filled {filled} empty slots.");
                EditorUtility.DisplayDialog("Sounds",
                    $"Done. Filled {filled} empty sound slots.\n\nPress Play and listen: footsteps, breathing when out of stamina, " +
                    "flashlight, guns, reloads, the pipe, impacts, pickups, enemies, lamp buzz and the facility hum.\n\n" +
                    "Your own sounds: drag them into the slot (it then won't be touched again).",
                    "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ============================================================================
        // Files
        // ============================================================================

        private static void WriteMissingFiles()
        {
            var recipes = new Dictionary<string, Func<float[]>>();
            DefineRecipes(recipes);

            bool wroteAny = false;
            // Recipes rewritten since the files were first generated are written again, once.
            string stamp = OutDir + "/.recipes_v" + RecipeVersion;
            bool upgrade = !File.Exists(stamp);
            foreach (KeyValuePair<string, Func<float[]>> recipe in recipes)
            {
                string path = OutDir + "/" + recipe.Key + ".wav";
                if (File.Exists(path) && !(upgrade && IsRevised(recipe.Key))) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                SfxBuffer.WriteWav(path, recipe.Value());
                wroteAny = true;
            }
            if (upgrade) { Directory.CreateDirectory(OutDir); File.WriteAllText(stamp, RecipeVersion.ToString()); }
            if (wroteAny) AssetDatabase.Refresh();
        }

        /// <summary>Bump when recipes change; list the changed ones in IsRevised.</summary>
        private const int RecipeVersion = 6;

        /// <summary>v4: guttural monster voices and louder gunshots.</summary>
        private static bool IsRevised(string name) =>
            name == "Ambience/VentWind" || name.StartsWith("Enemies/") || (name.StartsWith("Weapons/") && name.Contains("_Fire_"));

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(OutDir + "/" + name + ".wav");

        /// <summary>For other builders: writes any missing generated sounds (existing files are kept).</summary>
        public static void EnsureGenerated() => WriteMissingFiles();

        /// <summary>For other builders: a generated clip by name, e.g. "Doors/Hinge_Open" (null if missing).</summary>
        public static AudioClip Load(string name) => (name.StartsWith("Doors/") ? RecordedSounds.Load(name) : null) ?? Clip(name);

        private static AudioClip[] Clips(string prefix, int count)
        {
            var list = new List<AudioClip>();
            for (int i = 1; i <= count; i++)
            {
                AudioClip c = Clip(prefix + "_" + i);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        // ============================================================================
        // Recipes
        // ============================================================================

        private static void DefineRecipes(Dictionary<string, Func<float[]>> recipes)
        {
            // --- Footsteps
            for (int i = 1; i <= 4; i++)
            {
                int seed = i * 17;
                recipes["Footsteps/Concrete_" + i] = () => StepConcrete(seed, false);
                recipes["Footsteps/Metal_" + i] = () => StepMetal(seed, false);
                recipes["Footsteps/Water_" + i] = () => StepWater(seed, false);
            }
            recipes["Footsteps/Concrete_Land"] = () => StepConcrete(99, true);
            recipes["Footsteps/Metal_Land"] = () => StepMetal(99, true);
            recipes["Footsteps/Water_Land"] = () => StepWater(99, true);

            // --- Player
            recipes["Player/BreathingLoop"] = Breathing;
            recipes["Player/Flashlight_On"] = () => new SfxBuffer(0.12f, 1).Click(0f, 3200f, 1f).Click(0.018f, 2300f, 0.7f).Finish(0.6f);
            recipes["Player/Flashlight_Off"] = () => new SfxBuffer(0.1f, 2).Click(0f, 2500f, 1f).Click(0.012f, 1900f, 0.4f).Finish(0.55f);
            recipes["Player/Flashlight_Empty"] = () => new SfxBuffer(0.12f, 3).Click(0f, 1300f, 1f)
                .Noise(0f, 0.05f, 0.0005f, 0.01f, 0.4f, 300f, 2500f).Finish(0.45f);
            recipes["Player/Flashlight_BatteryDead"] = () => new SfxBuffer(0.7f, 4)
                .Tone(0f, 0.6f, 1500f, 160f, 0.005f, 0.22f, 0.5f).Tone(0f, 0.6f, 3000f, 320f, 0.005f, 0.15f, 0.15f)
                .Click(0.45f, 1800f, 0.6f).Finish(0.6f);

            // --- Pickups
            recipes["Pickups/Battery"] = () => new SfxBuffer(0.3f, 5).Click(0f, 2800f, 1f)
                .Noise(0.02f, 0.15f, 0.002f, 0.04f, 0.5f, 2000f, 7000f).Click(0.1f, 3600f, 0.6f).Finish(0.7f);
            recipes["Pickups/Ammo"] = AmmoRattle;
            recipes["Pickups/Medkit"] = () => new SfxBuffer(0.6f, 6) // zip and a fabric rustle
                .Custom((t, rnd) => t < 0.32f && Mathf.Repeat(t, 0.011f) < 0.002f ? rnd() * 0.6f : 0f)
                .Noise(0f, 0.35f, 0.01f, 0.2f, 0.35f, 1500f, 7000f).Noise(0.3f, 0.25f, 0.02f, 0.1f, 0.4f, 300f, 2500f)
                .Click(0.34f, 900f, 0.4f).Finish(0.65f);

            // --- Pistol
            for (int i = 1; i <= 3; i++) { int seed = i * 7; recipes["Weapons/Pistol_Fire_" + i] = () => CreatureSounds.Gunshot(seed, 1f); }
            recipes["Weapons/Pistol_Dry"] = () => DryFire(11);
            recipes["Weapons/Pistol_MagOut"] = () => new SfxBuffer(0.35f, 12).Click(0f, 2200f, 0.8f)
                .Noise(0.02f, 0.16f, 0.01f, 0.05f, 0.5f, 1500f, 6000f).Tone(0.17f, 0.06f, 300f, 200f, 0.001f, 0.012f, 0.4f).Finish();
            recipes["Weapons/Pistol_MagInSlide"] = () => new SfxBuffer(0.75f, 13)
                .Noise(0f, 0.06f, 0.003f, 0.02f, 0.5f, 1200f, 6000f).Click(0.06f, 1900f, 1f)
                .Tone(0.06f, 0.06f, 220f, 150f, 0.0005f, 0.015f, 0.6f)
                .Noise(0.36f, 0.12f, 0.005f, 0.05f, 0.5f, 1500f, 7000f).Click(0.48f, 3000f, 1f).Click(0.5f, 2000f, 0.6f).Finish();
            recipes["Weapons/Pistol_Equip"] = () => Equip(14);

            // --- Shotgun
            for (int i = 1; i <= 2; i++) { int seed = i * 9; recipes["Weapons/Shotgun_Fire_" + i] = () => CreatureSounds.Gunshot(seed, 2f); }
            recipes["Weapons/Shotgun_Dry"] = () => DryFire(21);
            recipes["Weapons/Shotgun_ReloadStart"] = () => new SfxBuffer(0.3f, 22)
                .Noise(0f, 0.15f, 0.02f, 0.06f, 0.4f, 800f, 4000f).Click(0.1f, 2400f, 0.6f).Finish(0.7f);
            recipes["Weapons/Shotgun_Insert"] = () => new SfxBuffer(0.2f, 23)
                .Noise(0f, 0.07f, 0.005f, 0.025f, 0.6f, 1500f, 7000f).Click(0.06f, 2000f, 0.9f)
                .Tone(0.06f, 0.05f, 350f, 250f, 0.0005f, 0.012f, 0.4f).Finish(0.75f);
            recipes["Weapons/Shotgun_Pump"] = () => new SfxBuffer(0.5f, 24)
                .Noise(0f, 0.1f, 0.005f, 0.04f, 0.6f, 600f, 5000f).Click(0.1f, 1600f, 1f)
                .Tone(0.1f, 0.06f, 180f, 120f, 0.0005f, 0.02f, 0.6f)
                .Noise(0.18f, 0.09f, 0.005f, 0.035f, 0.6f, 600f, 5000f).Click(0.27f, 2200f, 1f).Finish();
            recipes["Weapons/Shotgun_Equip"] = () => Equip(25);

            // --- Pipe
            recipes["Weapons/Pipe_Swing_1"] = () => new SfxBuffer(0.4f, 31).Sweep(0f, 0.35f, 260f, 1000f, 1.4f, 1f).Finish(0.75f);
            recipes["Weapons/Pipe_Swing_2"] = () => new SfxBuffer(0.4f, 32).Sweep(0f, 0.32f, 320f, 850f, 1.6f, 1f).Finish(0.75f);
            recipes["Weapons/Pipe_HitWorld"] = () => new SfxBuffer(1.1f, 33)
                .Ring(0f, 1.1f, new[] { 520f, 1430f, 2780f, 4150f }, 0.35f, 0.8f)
                .Noise(0f, 0.06f, 0.0005f, 0.01f, 1f, 500f, 8000f).Tone(0f, 0.12f, 160f, 90f, 0.0005f, 0.03f, 0.6f).Finish();
            recipes["Weapons/Pipe_HitFlesh"] = () => FleshHit(34);
            recipes["Weapons/Pipe_Equip"] = () => new SfxBuffer(0.4f, 35).Noise(0f, 0.25f, 0.03f, 0.08f, 0.4f, 400f, 3000f)
                .Ring(0.15f, 0.25f, new[] { 610f, 1650f }, 0.06f, 0.25f).Finish(0.6f);

            // --- Revolver (Phase 10): a heavier, longer boom than the pistol
            for (int i = 1; i <= 2; i++)
            {
                int seed = 60 + i;
                recipes["Weapons/Revolver_Fire_" + i] = () => CreatureSounds.Gunshot(seed, 1.5f);
            }
            recipes["Weapons/Revolver_Dry"] = () => new SfxBuffer(0.2f, 63).Click(0f, 1900f, 1f).Click(0.05f, 2400f, 0.6f).Finish(0.6f);
            recipes["Weapons/Revolver_Open"] = () => new SfxBuffer(0.45f, 64).Click(0f, 2100f, 0.9f)
                .Noise(0.02f, 0.2f, 0.01f, 0.06f, 0.4f, 1500f, 7000f).Ring(0.05f, 0.3f, new[] { 2900f, 4100f }, 0.05f, 0.15f).Finish(0.7f);
            recipes["Weapons/Revolver_Close"] = () => new SfxBuffer(0.6f, 65)
                .Custom((t, rnd) => t < 0.3f ? rnd() * 0.25f * (Mathf.Sin(t * 260f) > 0.85f ? 1f : 0.05f) : 0f) // spin ratchet
                .Click(0.33f, 1800f, 1f).Tone(0.33f, 0.06f, 260f, 180f, 0.0005f, 0.015f, 0.5f).Click(0.45f, 2600f, 0.7f).Finish(0.75f);
            recipes["Weapons/Revolver_Equip"] = () => Equip(66);

            // --- SMG (Phase 10): short, snappy shots for full-auto
            for (int i = 1; i <= 3; i++)
            {
                int seed = 70 + i;
                recipes["Weapons/Smg_Fire_" + i] = () => CreatureSounds.Gunshot(seed, 0.6f);
            }
            recipes["Weapons/Smg_Dry"] = () => DryFire(74);
            recipes["Weapons/Smg_MagOut"] = () => new SfxBuffer(0.35f, 75).Click(0f, 2000f, 0.8f)
                .Noise(0.02f, 0.14f, 0.01f, 0.05f, 0.5f, 1500f, 6000f).Finish();
            recipes["Weapons/Smg_MagIn"] = () => new SfxBuffer(0.7f, 76)
                .Noise(0f, 0.06f, 0.003f, 0.02f, 0.5f, 1200f, 6000f).Click(0.06f, 1700f, 1f)
                .Noise(0.38f, 0.1f, 0.005f, 0.04f, 0.6f, 1500f, 7000f).Click(0.5f, 2800f, 1f).Click(0.53f, 2100f, 0.7f).Finish();
            recipes["Weapons/Smg_Equip"] = () => Equip(77);

            // --- Flare gun (Phase 10): a hollow pop and a hissing flare
            recipes["Weapons/Flare_Fire"] = () => new SfxBuffer(1.3f, 80)
                .Tone(0f, 0.18f, 85f, 45f, 0.001f, 0.05f, 1f).Noise(0f, 0.12f, 0.001f, 0.03f, 0.9f, 100f, 2500f)
                .Noise(0.04f, 1.2f, 0.05f, 0.5f, 0.35f, 2500f, 9000f).Finish(0.85f);
            recipes["Weapons/Flare_Dry"] = () => DryFire(81);
            recipes["Weapons/Flare_Open"] = () => new SfxBuffer(0.4f, 82).Click(0f, 1500f, 1f)
                .Tone(0f, 0.08f, 300f, 220f, 0.0005f, 0.02f, 0.5f).Noise(0.05f, 0.15f, 0.01f, 0.05f, 0.3f, 800f, 4000f).Finish(0.7f);
            recipes["Weapons/Flare_Close"] = () => new SfxBuffer(0.35f, 83).Noise(0f, 0.08f, 0.005f, 0.03f, 0.5f, 1000f, 6000f)
                .Click(0.1f, 1300f, 1f).Tone(0.1f, 0.08f, 200f, 140f, 0.0005f, 0.02f, 0.7f).Finish(0.75f);
            recipes["Weapons/Flare_Equip"] = () => Equip(84);
            recipes["Weapons/Flare_Burn"] = () => new SfxBuffer(3f, 85)
                .Noise(0f, 3f, 0.01f, 10f, 0.5f, 1800f, 8000f)
                .Custom((t, rnd) => Mathf.Abs(rnd()) > 0.997f ? rnd() * 0.8f : 0f) // sparse crackle
                .FinishLoop(0.3f, 0.6f);
            recipes["Weapons/Flare_Impact"] = () => new SfxBuffer(0.8f, 86).Tone(0f, 0.1f, 140f, 70f, 0.001f, 0.03f, 0.8f)
                .Noise(0f, 0.08f, 0.001f, 0.02f, 0.6f, 300f, 4000f).Noise(0.03f, 0.75f, 0.02f, 0.3f, 0.4f, 3000f, 10000f).Finish(0.8f);

            // --- Fire axe (Phase 10): heavier and lower than the pipe
            recipes["Weapons/Axe_Swing_1"] = () => new SfxBuffer(0.5f, 90).Sweep(0f, 0.45f, 180f, 700f, 1.3f, 1f).Finish(0.8f);
            recipes["Weapons/Axe_Swing_2"] = () => new SfxBuffer(0.5f, 91).Sweep(0f, 0.42f, 220f, 620f, 1.5f, 1f).Finish(0.8f);
            recipes["Weapons/Axe_HitWorld"] = () => new SfxBuffer(0.9f, 92)
                .Ring(0f, 0.9f, new[] { 380f, 1150f, 2350f }, 0.22f, 0.7f)
                .Noise(0f, 0.08f, 0.0005f, 0.015f, 1f, 300f, 7000f).Tone(0f, 0.15f, 120f, 70f, 0.0005f, 0.04f, 0.8f).Finish();
            recipes["Weapons/Axe_HitFlesh"] = () => new SfxBuffer(0.45f, 93)
                .Noise(0f, 0.2f, 0.001f, 0.04f, 1f, 50f, 900f).Tone(0f, 0.15f, 80f, 45f, 0.001f, 0.045f, 1f)
                .Sweep(0.01f, 0.18f, 1100f, 400f, 2f, 0.7f).Finish(0.9f);
            recipes["Weapons/Axe_Equip"] = () => new SfxBuffer(0.45f, 94).Noise(0f, 0.3f, 0.04f, 0.09f, 0.4f, 300f, 2500f)
                .Ring(0.18f, 0.25f, new[] { 450f, 1300f }, 0.07f, 0.25f).Finish(0.6f);

            // --- Lift ride and puzzles (Phase 11)
            recipes["Events/LiftTravel"] = () => new SfxBuffer(3.5f, 100)
                .Noise(0f, 3.5f, 0.6f, 1.2f, 0.7f, 30f, 400f)                       // shaft rumble
                .Tone(0f, 3.5f, 48f, 44f, 0.5f, 1.5f, 0.5f)
                .Custom((t, rnd) => Mathf.Abs(rnd()) > 0.9993f ? rnd() * 0.6f : 0f) // cable ticks
                .Ring(1.6f, 1.2f, new[] { 310f, 760f }, 0.4f, 0.15f)                 // a groan of metal
                .Finish(0.8f);
            recipes["Events/LiftArrive"] = () => new SfxBuffer(2.2f, 101)
                .Noise(0f, 0.25f, 0.005f, 0.1f, 0.8f, 40f, 900f).Tone(0f, 0.3f, 70f, 40f, 0.002f, 0.1f, 0.8f) // thud
                .Ring(0.45f, 1.7f, new[] { 1046f, 2093f, 3140f }, 0.7f, 0.35f).Finish(0.8f);                  // ding
            recipes["Puzzle/FuseInsert"] = () => new SfxBuffer(0.5f, 102)
                .Noise(0f, 0.08f, 0.005f, 0.03f, 0.5f, 800f, 5000f).Click(0.08f, 1500f, 1f)
                .Tone(0.08f, 0.05f, 240f, 160f, 0.0005f, 0.015f, 0.6f).Noise(0.12f, 0.3f, 0.002f, 0.1f, 0.35f, 2500f, 9000f) // zap
                .Finish(0.8f);
            recipes["Puzzle/Missing"] = () => new SfxBuffer(0.35f, 103)
                .Click(0f, 900f, 0.8f).Tone(0f, 0.25f, 180f, 150f, 0.002f, 0.08f, 0.5f).Finish(0.6f);
            recipes["Puzzle/PowerUp"] = () => new SfxBuffer(4f, 104)
                .Click(0f, 1200f, 1f).Noise(0f, 0.15f, 0.001f, 0.05f, 0.8f, 200f, 6000f)
                .Tone(0.1f, 3.9f, 30f, 60f, 1.2f, 1.5f, 0.8f).Tone(0.1f, 3.9f, 60f, 120f, 1.4f, 1.5f, 0.35f) // generator spin-up
                .Noise(0.3f, 3.7f, 0.8f, 1.5f, 0.25f, 80f, 700f).Finish(0.85f);
            recipes["Puzzle/DialClick"] = () => new SfxBuffer(0.12f, 105).Click(0f, 3200f, 0.9f).Click(0.015f, 2100f, 0.4f).Finish(0.55f);
            recipes["Puzzle/DialOpen"] = () => new SfxBuffer(0.8f, 106)
                .Click(0f, 1800f, 1f).Click(0.05f, 1300f, 0.8f).Tone(0.05f, 0.12f, 220f, 140f, 0.001f, 0.04f, 0.7f)
                .Noise(0.1f, 0.5f, 0.02f, 0.2f, 0.3f, 600f, 4000f).Finish(0.8f);
            recipes["Puzzle/BreakerFlip"] = () => new SfxBuffer(0.4f, 107)
                .Click(0f, 1100f, 1f).Tone(0f, 0.08f, 160f, 110f, 0.0005f, 0.025f, 0.8f).Noise(0.01f, 0.2f, 0.002f, 0.06f, 0.3f, 2000f, 8000f)
                .Finish(0.85f);
            recipes["Puzzle/Solved"] = () => new SfxBuffer(3f, 108) // heavy bolts releasing, a low groan
                .Click(0f, 600f, 1f).Tone(0f, 0.4f, 110f, 55f, 0.001f, 0.12f, 1f).Click(0.22f, 500f, 0.9f).Tone(0.22f, 0.4f, 95f, 50f, 0.001f, 0.12f, 0.8f)
                .Ring(0.25f, 2f, new[] { 131f, 307f, 529f }, 0.9f, 0.25f).Tone(0.4f, 2.2f, 62f, 48f, 0.3f, 1f, 0.45f)
                .Reverb(0.88f, 0.5f, 0.4f).Finish(0.7f);
            recipes["Ambience/GeneratorHum"] = () => new SfxBuffer(4f, 109)
                .Tone(0f, 4f, 60f, 60f, 0.01f, 100f, 0.6f).Tone(0f, 4f, 120f, 120f, 0.01f, 100f, 0.3f).Tone(0f, 4f, 180f, 180f, 0.01f, 100f, 0.12f)
                .Noise(0f, 4f, 0.01f, 100f, 0.15f, 100f, 1200f).FinishLoop(0.5f, 0.6f);
            recipes["Doors/Shutter"] = () => new SfxBuffer(3f, 110)
                .Noise(0f, 3f, 0.2f, 0.8f, 0.6f, 60f, 1500f)
                .Custom((t, rnd) => Mathf.Abs(Mathf.Sin(t * 38f)) > 0.97f ? rnd() * 0.5f : 0f) // chain links
                .Tone(2.75f, 0.25f, 90f, 50f, 0.002f, 0.08f, 1f).Finish(0.85f);

            // --- Levels 3-4 (Phase 12)
            recipes["Puzzle/ValveTurn"] = () => new SfxBuffer(0.9f, 120)
                .Tone(0f, 0.8f, 520f, 380f, 0.05f, 0.3f, 0.25f).Tone(0f, 0.8f, 1040f, 790f, 0.05f, 0.3f, 0.1f) // squeal
                .Noise(0f, 0.7f, 0.03f, 0.25f, 0.35f, 300f, 3000f).Click(0.72f, 700f, 0.9f).Finish(0.8f);
            recipes["Puzzle/Lever"] = () => new SfxBuffer(0.8f, 121)
                .Noise(0f, 0.2f, 0.01f, 0.08f, 0.5f, 200f, 3000f).Click(0.18f, 400f, 1f)
                .Tone(0.18f, 0.25f, 110f, 60f, 0.002f, 0.1f, 0.9f).Ring(0.2f, 0.6f, new[] { 230f, 610f }, 0.3f, 0.2f).Finish(0.85f);
            recipes["Ambience/Drain"] = () => new SfxBuffer(5f, 122)
                .Noise(0f, 5f, 0.1f, 100f, 0.6f, 60f, 900f)
                .Custom((t, rnd) => Mathf.Abs(rnd()) > 0.995f ? Mathf.Sin(t * 900f) * 0.4f : 0f) // bubbles
                .Tone(0f, 5f, 55f, 55f, 0.05f, 100f, 0.35f).FinishLoop(0.5f, 0.75f);
            recipes["Ambience/ElectricBuzz"] = () => new SfxBuffer(3f, 123)
                .Tone(0f, 3f, 100f, 100f, 0.01f, 100f, 0.4f).Tone(0f, 3f, 200f, 200f, 0.01f, 100f, 0.25f).Tone(0f, 3f, 300f, 300f, 0.01f, 100f, 0.15f)
                .Custom((t, rnd) => Mathf.Abs(rnd()) > 0.998f ? rnd() * 0.9f : 0f) // arcing crackle
                .Noise(0f, 3f, 0.01f, 100f, 0.12f, 2000f, 9000f).FinishLoop(0.4f, 0.7f);
            recipes["Events/Alarm"] = () => new SfxBuffer(2f, 124)
                .Tone(0f, 0.9f, 620f, 880f, 0.02f, 0.05f, 0.5f).Tone(1f, 0.9f, 620f, 880f, 0.02f, 0.05f, 0.5f)
                .Tone(0f, 0.9f, 310f, 440f, 0.02f, 0.05f, 0.2f).Tone(1f, 0.9f, 310f, 440f, 0.02f, 0.05f, 0.2f).FinishLoop(0.05f, 0.7f);
            recipes["Events/ElevatorArrive"] = () => new SfxBuffer(3f, 125)
                .Noise(0f, 1.5f, 0.3f, 0.6f, 0.6f, 40f, 700f).Tone(1.2f, 0.4f, 80f, 40f, 0.005f, 0.15f, 1f)
                .Ring(1.5f, 1.5f, new[] { 233f, 551f, 917f, 1388f }, 1.1f, 0.3f).Reverb(0.9f, 0.45f, 0.4f).Finish(0.85f);

            // --- Phase 13: adaptive music, stingers, distant sounds
            recipes["Music/Calm"] = MusicCalm;
            recipes["Music/Tension"] = MusicTension;
            recipes["Music/Chase"] = MusicChase;
            recipes["Music/Stinger_1"] = () => Stinger(131, 1f);
            recipes["Music/Stinger_2"] = () => Stinger(132, 0.84f);
            recipes["Music/Menu"] = MusicMenu;
            recipes["Distant/Moan"] = () => Wail(147, 118f, 3.6f);
            recipes["Distant/Drag"] = () => Drag(148);
            recipes["Distant/MetalGroan"] = () => new SfxBuffer(4.5f, 141)
                .Tone(0f, 4.5f, 72f, 48f, 0.6f, 2f, 0.6f).Tone(0.3f, 4f, 145f, 101f, 0.8f, 1.5f, 0.3f)
                .Sweep(0.2f, 4f, 300f, 180f, 6f, 0.5f).LowPass(2600f).Reverb(0.92f, 0.5f, 0.55f).Finish(0.8f);
            recipes["Distant/Scream"] = () => Wail(142, 330f, 2.4f);
            recipes["Distant/Knock"] = () => new SfxBuffer(2.4f, 143)
                .Click(0f, 160f, 1f).Click(0.38f, 150f, 0.9f).Click(0.76f, 165f, 1f).Click(1.7f, 140f, 0.7f)
                .Tone(0f, 0.3f, 90f, 60f, 0.002f, 0.1f, 0.6f).Tone(0.38f, 0.3f, 90f, 60f, 0.002f, 0.1f, 0.5f)
                .Tone(0.76f, 0.3f, 90f, 60f, 0.002f, 0.1f, 0.6f).LowPass(2200f).Reverb(0.9f, 0.5f, 0.5f).Finish(0.75f);
            recipes["Distant/PipeBang"] = () => new SfxBuffer(3.5f, 144)
                .Noise(0f, 0.15f, 0.001f, 0.05f, 0.8f, 200f, 4000f).Ring(0f, 3.4f, new[] { 187f, 412f, 733f, 1190f }, 1.1f, 0.6f).LowPass(3000f).Reverb(0.93f, 0.45f, 0.55f).Finish(0.8f);
            recipes["Distant/Steps"] = () =>
            {
                var b = new SfxBuffer(4f, 145);
                for (int i = 0; i < 7; i++) b.Noise(0.2f + i * 0.52f, 0.2f, 0.003f, 0.05f, 0.7f - i * 0.06f, 60f, 900f).Tone(0.2f + i * 0.52f, 0.15f, 80f, 50f, 0.003f, 0.05f, 0.5f);
                return b.LowPass(1600f).Reverb(0.88f, 0.5f, 0.5f).Finish(0.7f);
            };
            recipes["Distant/Whisper"] = () => new SfxBuffer(3f, 146)
                .Sweep(0f, 1.2f, 2500f, 4200f, 2f, 0.6f).Sweep(1.1f, 1.6f, 3800f, 2100f, 2f, 0.5f)
                .Custom((t, rnd) => rnd() * 0.08f * Mathf.Max(0f, Mathf.Sin(t * 9f)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3f))).Reverb(0.85f, 0.4f, 0.45f).Finish(0.6f);

            // --- Impacts
            recipes["Impacts/Concrete"] = ImpactConcrete;
            recipes["Impacts/Metal"] = () =>
            {
                var b = new SfxBuffer(0.8f, 42);
                float f = b.Rand(2400f, 3200f);
                return b.Noise(0f, 0.04f, 0.0003f, 0.005f, 1f, 2000f, 12000f)
                    .Tone(0f, 0.7f, f, f * 0.8f, 0.001f, 0.12f, 0.7f)
                    .Ring(0f, 0.5f, new[] { 1900f, 4300f }, 0.08f, 0.3f).Finish(0.8f);
            };
            recipes["Impacts/Water"] = () => new SfxBuffer(0.5f, 43)
                .Noise(0f, 0.25f, 0.002f, 0.05f, 0.8f, 500f, 4000f).Bubbles(0.03f, 0.25f, 6, 0.4f).Finish(0.75f);
            recipes["Impacts/Flesh"] = () => FleshHit(44);

            // --- Ambience
            recipes["Ambience/FacilityHum"] = FacilityHum;
            recipes["Ambience/LampBuzz"] = LampBuzz;
            recipes["Ambience/Drips"] = Drips;
            recipes["Ambience/VentWind"] = VentWind;
            recipes["Ambience/LowDrone"] = LowDrone;
            for (int i = 1; i <= 3; i++) { int seed = 70 + i; recipes["Ambience/Creak_" + i] = () => MetalCreak(seed); }

            // --- Phase 5: doors, items, UI, scares
            recipes["Doors/Hinge_Open"] = () => Creak(81, 0.9f, 1f);
            recipes["Doors/Hinge_Close"] = () =>
            {
                float[] creak = Creak(82, 0.45f, 0.7f);
                var b = new SfxBuffer(0.9f, 83);
                b.Custom((t, white) => { int i = (int)(t * SfxBuffer.Rate); return i < creak.Length ? creak[i] * 0.6f : 0f; });
                return b.Tone(0.42f, 0.35f, 95f, 55f, 0.001f, 0.08f, 1f).Noise(0.42f, 0.2f, 0.001f, 0.05f, 0.6f, 80f, 1200f)
                    .Click(0.43f, 900f, 0.8f).Ring(0.42f, 0.4f, new[] { 310f, 760f }, 0.12f, 0.15f).Finish(0.85f);
            };
            recipes["Doors/Locked"] = () =>
            {
                var b = new SfxBuffer(0.55f, 84);
                foreach (float s in new[] { 0f, 0.09f, 0.21f, 0.3f })
                {
                    b.Click(s, b.Rand(1300f, 1900f), 1f);
                    b.Ring(s, 0.12f, new[] { b.Rand(900f, 1100f), b.Rand(2400f, 2800f) }, 0.03f, 0.35f);
                    b.Tone(s, 0.06f, 140f, 100f, 0.0005f, 0.015f, 0.5f);
                }
                return b.Tone(0.38f, 0.15f, 420f, 420f, 0.002f, 0.1f, 0.25f).Finish(0.8f); // reader's "denied" buzz
            };
            recipes["Doors/Unlock"] = () => new SfxBuffer(0.7f, 85)
                .Tone(0f, 0.09f, 1760f, 1760f, 0.002f, 0.06f, 0.5f).Tone(0.11f, 0.12f, 2350f, 2350f, 0.002f, 0.08f, 0.5f)
                .Click(0.3f, 700f, 1f).Tone(0.3f, 0.2f, 120f, 80f, 0.001f, 0.05f, 0.7f).Noise(0.3f, 0.1f, 0.001f, 0.03f, 0.4f, 200f, 3000f)
                .Finish(0.8f);
            recipes["Doors/Bash"] = () => new SfxBuffer(1.2f, 86)
                .Tone(0f, 0.5f, 85f, 45f, 0.001f, 0.15f, 1f).Noise(0f, 0.35f, 0.0005f, 0.08f, 1f, 60f, 5000f)
                .Click(0.005f, 600f, 1f).Ring(0f, 1.1f, new[] { 240f, 610f, 1350f }, 0.3f, 0.3f)
                .Noise(0.25f, 0.6f, 0.01f, 0.2f, 0.25f, 300f, 2500f).Finish(0.95f);
            recipes["Items/Keycard"] = () => new SfxBuffer(0.35f, 87).Click(0f, 3000f, 0.8f)
                .Noise(0.01f, 0.08f, 0.002f, 0.03f, 0.3f, 3000f, 9000f).Tone(0.12f, 0.1f, 2600f, 2600f, 0.002f, 0.06f, 0.35f).Finish(0.65f);
            recipes["Items/Paper"] = () =>
            {
                var b = new SfxBuffer(0.6f, 88);
                for (int k = 0; k < 9; k++) b.Noise(b.Rand(0f, 0.45f), 0.06f, 0.002f, b.Rand(0.01f, 0.03f), b.Rand(0.3f, 1f), 1800f, 9000f);
                return b.Noise(0f, 0.5f, 0.08f, 0.2f, 0.15f, 600f, 4000f).Finish(0.6f);
            };
            recipes["UI/Open"] = () => new SfxBuffer(0.25f, 89).Click(0f, 1400f, 0.6f).Noise(0f, 0.15f, 0.005f, 0.05f, 0.25f, 500f, 3000f).Finish(0.45f);
            recipes["UI/Close"] = () => new SfxBuffer(0.2f, 90).Click(0f, 1000f, 0.6f).Noise(0f, 0.1f, 0.003f, 0.04f, 0.2f, 400f, 2500f).Finish(0.4f);
            recipes["UI/Navigate"] = () => new SfxBuffer(0.08f, 91).Click(0f, 2200f, 1f).Finish(0.3f);
            recipes["Scares/Sting_1"] = () => DarkSting(92, new[] { 98f, 103.8f, 146.8f, 155.6f, 207.7f });
            recipes["Scares/Sting_2"] = () => DarkSting(93, new[] { 116.5f, 123.5f, 174.6f, 246.9f, 261.6f });
            // --- Phase 6: objectives, power, lift, ending
            // --- Phase 7: hit marker
            recipes["UI/HitTick"] = () => new SfxBuffer(0.09f, 130).Click(0f, 3400f, 0.7f).Click(0.004f, 1700f, 0.35f).Finish(0.32f);
            recipes["UI/KillTick"] = () => new SfxBuffer(0.4f, 131)
                .Click(0f, 2600f, 0.8f).Tone(0f, 0.32f, 150f, 70f, 0.002f, 0.2f, 0.7f).Tone(0.01f, 0.2f, 300f, 140f, 0.002f, 0.1f, 0.2f)
                .Finish(0.42f);
            recipes["UI/Objective"] = () => new SfxBuffer(3.5f, 95) // a low thud and a sour swell, no "success" chime
                .Tone(0f, 0.8f, 70f, 40f, 0.002f, 0.3f, 0.9f).Noise(0f, 0.2f, 0.001f, 0.06f, 0.3f, 60f, 800f)
                .Tone(0.05f, 2.4f, 293.7f, 292.4f, 0.4f, 1.2f, 0.25f).Tone(0.05f, 2.4f, 311.1f, 312.6f, 0.4f, 1.2f, 0.2f)
                .Tone(0.05f, 2.4f, 207.7f, 206.9f, 0.5f, 1f, 0.1f)
                .Reverb(0.9f, 0.5f, 0.45f).Finish(0.5f);
            recipes["Events/PowerOn"] = () =>
            {
                var b = new SfxBuffer(3.2f, 96);
                b.Click(0f, 500f, 1f).Tone(0f, 0.25f, 110f, 70f, 0.001f, 0.08f, 1f).Noise(0f, 0.15f, 0.001f, 0.05f, 0.6f, 100f, 3000f);
                b.Custom((t, white) =>
                {
                    if (t < 0.25f) return 0f;
                    float x = t - 0.25f;
                    float f = Mathf.Lerp(40f, 100f, Mathf.Clamp01(x / 1.6f)); // generator spinning up to mains hum
                    float env = Mathf.Clamp01(x / 0.6f) * Mathf.Clamp01((3.1f - t) / 0.8f);
                    return (Mathf.Sin(2f * Mathf.PI * f * x) + 0.4f * Mathf.Sin(4f * Mathf.PI * f * x) + 0.2f * Mathf.Sin(6f * Mathf.PI * f * x))
                           * env * 0.35f;
                });
                return b.Click(1.9f, 2400f, 0.5f).Click(2.05f, 2400f, 0.5f).Finish(0.85f);
            };
            recipes["Events/LiftDepart"] = () =>
            {
                var b = new SfxBuffer(7f, 97);
                b.Tone(0f, 0.4f, 90f, 50f, 0.001f, 0.15f, 1f).Noise(0f, 0.3f, 0.001f, 0.1f, 0.7f, 60f, 2500f)
                    .Ring(0f, 1.2f, new[] { 180f, 470f, 980f }, 0.4f, 0.3f); // brake releases with a clank
                float brown = 0f;
                b.Custom((t, white) =>
                {
                    if (t < 0.6f) return 0f;
                    float x = t - 0.6f;
                    float env = Mathf.Clamp01(x / 1.5f) * Mathf.Clamp01((7f - t) / 2f);
                    float motor = Mathf.Sin(2f * Mathf.PI * (60f + 8f * Mathf.Clamp01(x / 3f)) * x) * 0.5f
                                  + Mathf.Sin(2f * Mathf.PI * 120f * x) * 0.2f;
                    brown = Mathf.Clamp(brown + white() * 0.02f, -1f, 1f) * 0.997f;
                    float judder = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 2.3f * x);
                    return (motor + brown * 0.9f) * env * judder * 0.5f;
                });
                return b.Ring(3.2f, 1f, new[] { 260f, 690f }, 0.3f, 0.15f).Finish(0.9f);
            };
            recipes["Doors/Slide"] = () => new SfxBuffer(1.8f, 99)
                .Click(0f, 900f, 0.8f).Tone(0f, 0.12f, 120f, 90f, 0.001f, 0.05f, 0.6f)
                .Noise(0.05f, 1.4f, 0.15f, 0.5f, 0.5f, 80f, 1200f).Sweep(0.05f, 1.4f, 300f, 520f, 3f, 0.35f)
                .Tone(1.45f, 0.3f, 95f, 60f, 0.001f, 0.1f, 0.9f).Click(1.46f, 700f, 0.9f).Finish(0.8f);
            recipes["Music/Ending"] = () =>
            {
                // A slow, hollow pad: minor chord resolving to a bare fifth, swelling and fading.
                var b = new SfxBuffer(20f, 98);
                float[] chordA = { 110f, 130.8f, 164.8f, 220f };
                float[] chordB = { 98f, 146.8f, 196f, 293.7f };
                b.Custom((t, white) =>
                {
                    float mix = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 12f, t));
                    float env = Mathf.Clamp01(t / 3f) * Mathf.Clamp01((20f - t) / 6f);
                    float s = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.Sin(2f * Mathf.PI * chordA[i] * t + i) + 0.3f * Mathf.Sin(2f * Mathf.PI * chordA[i] * 1.003f * t);
                        float c = Mathf.Sin(2f * Mathf.PI * chordB[i] * t + i) + 0.3f * Mathf.Sin(2f * Mathf.PI * chordB[i] * 0.997f * t);
                        s += Mathf.Lerp(a, c, mix);
                    }
                    float breathe = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * t / 5f);
                    return s * env * breathe * 0.12f;
                });
                return b.Reverb(0.92f, 0.5f, 0.4f).Finish(0.6f);
            };

            recipes["Scares/Bang"] = () => new SfxBuffer(2.6f, 94)
                .Tone(0f, 1f, 70f, 38f, 0.002f, 0.4f, 1f).Noise(0f, 0.5f, 0.001f, 0.15f, 0.8f, 40f, 1500f)
                .Ring(0f, 2.5f, new[] { 130f, 345f, 690f, 1210f }, 0.9f, 0.35f)
                .Noise(0.6f, 1.6f, 0.1f, 0.6f, 0.15f, 100f, 900f).Finish(0.95f);

            CreatureSounds.Define(recipes); // monsters and the "something is near" music
        }

        private static float[] StepConcrete(int seed, bool landing)
        {
            var b = new SfxBuffer(landing ? 0.45f : 0.3f, seed);
            float k = landing ? 1.6f : 1f;
            b.Noise(0f, 0.15f * k, 0.002f, 0.018f * k, 1f, 50f, landing ? 600f : 900f);
            b.Tone(0f, 0.1f * k, 110f / k, 60f / k, 0.001f, 0.02f * k, 0.5f * k);
            b.Noise(b.Rand(0.03f, 0.055f), 0.15f, 0.01f, 0.035f, 0.3f, 1500f, 6000f); // gritty scuff
            return b.Finish(landing ? 0.9f : 0.75f);
        }

        private static float[] StepMetal(int seed, bool landing)
        {
            var b = new SfxBuffer(landing ? 0.9f : 0.6f, seed);
            float j = b.Rand(0.93f, 1.07f);
            b.Noise(0f, 0.12f, 0.002f, 0.02f, 0.9f, 60f, 1200f);
            b.Ring(0.002f, landing ? 0.85f : 0.55f, new[] { 380f * j, 940f * j, 1570f * j, 2350f * j, 3300f * j }, landing ? 0.25f : 0.11f, 0.45f);
            b.Noise(0.01f, 0.08f, 0.002f, 0.025f, 0.35f, 2000f, 8000f); // grate rattle
            return b.Finish(landing ? 0.9f : 0.75f);
        }

        private static float[] StepWater(int seed, bool landing)
        {
            var b = new SfxBuffer(landing ? 0.7f : 0.45f, seed);
            float k = landing ? 1.7f : 1f;
            b.Noise(0f, 0.3f * k, 0.004f, 0.07f * k, 0.8f, 350f, 3000f);
            b.Noise(0.02f, 0.3f * k, 0.02f, 0.09f * k, 0.4f, 2000f, 8000f);
            b.Bubbles(0.02f, 0.2f * k, landing ? 9 : 5, 0.3f);
            return b.Finish(landing ? 0.9f : 0.75f);
        }

        /// <summary>Two ragged breath cycles (inhale through the mouth, heavier exhale), looping.</summary>
        private static float[] Breathing()
        {
            var b = new SfxBuffer(4.25f, 51);
            for (int cycle = 0; cycle < 3; cycle++)
            {
                float t = cycle * 2f;
                b.Sweep(t, 0.8f, 650f, 1300f, 1.1f, 0.5f);          // inhale
                b.Sweep(t + 0.9f, 1.0f, 1100f, 550f, 0.9f, 0.85f);  // exhale
                b.Noise(t + 0.9f, 0.9f, 0.1f, 0.5f, 0.12f, 80f, 400f); // chest rasp
            }
            return b.FinishLoop(0.25f, 0.8f);
        }

        private static float[] AmmoRattle()
        {
            var b = new SfxBuffer(0.4f, 52);
            b.Noise(0f, 0.1f, 0.002f, 0.02f, 0.5f, 100f, 1200f); // cardboard box
            for (int i = 0; i < 8; i++)
            {
                float f = b.Rand(3000f, 5200f);
                b.Tone(b.Rand(0f, 0.25f), 0.06f, f, f * 0.99f, 0.0005f, 0.012f, b.Rand(0.25f, 0.6f));
            }
            return b.Finish(0.7f);
        }

        private static float[] DryFire(int seed) => new SfxBuffer(0.15f, seed)
            .Click(0f, 2600f, 1f).Click(0.012f, 1800f, 0.5f).Noise(0f, 0.05f, 0.0005f, 0.008f, 0.3f, 1000f, 6000f).Finish(0.6f);

        private static float[] Equip(int seed) => new SfxBuffer(0.35f, seed)
            .Noise(0f, 0.2f, 0.03f, 0.07f, 0.4f, 500f, 4000f).Click(0.13f, 2600f, 0.6f).Finish(0.6f);

        private static float[] FleshHit(int seed) => new SfxBuffer(0.35f, seed)
            .Noise(0f, 0.15f, 0.001f, 0.03f, 1f, 60f, 700f).Tone(0f, 0.12f, 95f, 55f, 0.001f, 0.035f, 0.9f)
            .Sweep(0.01f, 0.14f, 900f, 450f, 2f, 0.6f).Finish(0.85f);

        private static float[] ImpactConcrete()
        {
            var b = new SfxBuffer(0.4f, 41);
            b.Noise(0f, 0.05f, 0.0003f, 0.006f, 1f, 1500f, 10000f);
            b.Noise(0f, 0.08f, 0.0005f, 0.015f, 0.5f, 200f, 2500f);
            for (int i = 0; i < 6; i++)
                b.Noise(b.Rand(0.02f, 0.3f), 0.03f, 0.0005f, 0.006f, b.Rand(0.1f, 0.3f), 2000f, 8000f); // falling grit
            return b.Finish(0.8f);
        }

        /// <summary>Mains hum, slowly breathing low rumble and a distant metal groan. Loops every 12 s.</summary>
        private static float[] FacilityHum()
        {
            var b = new SfxBuffer(13f, 61);
            float brown = 0f;
            b.Custom((t, white) =>
            {
                float swell = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * t / 6f);
                float hum = 0.22f * Mathf.Sin(2f * Mathf.PI * 50f * t) + 0.1f * Mathf.Sin(2f * Mathf.PI * 100f * t)
                            + 0.05f * Mathf.Sin(2f * Mathf.PI * 150f * t);
                brown = Mathf.Clamp(brown + white() * 0.02f, -1f, 1f) * 0.998f;
                float rumble = brown * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 4f));
                return (hum * swell + rumble * 0.8f) * 0.5f;
            });
            b.Ring(6.5f, 3f, new[] { 150f, 395f, 710f }, 1.2f, 0.06f); // far-off metal groan
            b.Tone(6.5f, 3f, 70f, 52f, 0.6f, 1.5f, 0.08f);
            return b.FinishLoop(1f, 0.7f);
        }

        /// <summary>Stick-slip hinge creak: a train of tiny resonant clicks whose rate wanders.</summary>
        private static float[] Creak(int seed, float length, float pitch)
        {
            var b = new SfxBuffer(length + 0.1f, seed);
            float rateWobble = b.Rand(0.7f, 1.3f);
            float res1 = b.Rand(950f, 1250f) * pitch, res2 = b.Rand(2100f, 2600f) * pitch;
            float phase = 0f, lastPulse = -1f;
            b.Custom((t, white) =>
            {
                if (t > length) return 0f;
                float x = t / length;
                float rate = (28f + 55f * Mathf.Sin(Mathf.PI * x) + 15f * Mathf.Sin(2f * Mathf.PI * rateWobble * 3f * t)) * pitch;
                phase += rate / SfxBuffer.Rate;
                if (phase >= 1f) { phase -= 1f; lastPulse = t; }
                if (lastPulse < 0f) return 0f;
                float d = t - lastPulse;
                float env = Mathf.Sin(Mathf.PI * x);
                return env * (Mathf.Exp(-d * 380f) * Mathf.Sin(2f * Mathf.PI * res1 * d)
                              + 0.45f * Mathf.Exp(-d * 520f) * Mathf.Sin(2f * Mathf.PI * res2 * d) + white() * 0.02f);
            });
            return b.Finish(0.75f);
        }

        /// <summary>A dissonant orchestral-style stab: detuned cluster, hard attack, long tail.</summary>
        private static float[] Sting(int seed, float[] cluster)
        {
            var b = new SfxBuffer(3.2f, seed);
            float[] detune = new float[cluster.Length];
            for (int i = 0; i < detune.Length; i++) detune[i] = b.Rand(-1.5f, 1.5f);
            b.Custom((t, white) =>
            {
                float env = Mathf.Clamp01(t / 0.015f) * (0.35f + 0.65f * Mathf.Exp(-t * 3f)) * Mathf.Clamp01((3.1f - t) / 1.5f);
                float trem = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                float s = 0f;
                for (int i = 0; i < cluster.Length; i++)
                {
                    float f = cluster[i] + detune[i];
                    s += Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(4f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(6f * Mathf.PI * f * t);
                }
                return s * env * trem * 0.12f;
            });
            return b.Noise(0f, 0.4f, 0.001f, 0.12f, 0.5f, 200f, 6000f).Tone(0f, 1.2f, 55f, 41f, 0.002f, 0.5f, 0.6f).Finish(0.95f);
        }

        private static float[] DarkSting(int seed, float[] cluster)
        {
            var b = new SfxBuffer(5f, seed);
            b.Mix(0f, Sting(seed, cluster), 1f);
            return b.Saturate(1.3f).Reverb(0.92f, 0.45f, 0.4f).Finish(0.95f);
        }

        /// <summary>Water dripping into puddles in a big space. Loops (8 s).</summary>
        private static float[] Drips()
        {
            var b = new SfxBuffer(8f, 63);
            const int count = 14;
            var times = new float[count];
            var freqs = new float[count];
            var amps = new float[count];
            for (int i = 0; i < count; i++)
            {
                times[i] = b.Rand(0.1f, 7.3f);
                freqs[i] = b.Rand(900f, 1900f);
                amps[i] = b.Rand(0.25f, 1f);
            }
            float brown = 0f;
            b.Custom((t, white) =>
            {
                float s = 0f;
                for (int i = 0; i < count; i++)
                {
                    float d = t - times[i];
                    if (d < 0f || d > 0.12f) continue;
                    float f = freqs[i] * (1f + d * 9f); // drops "bloop" upwards
                    s += Mathf.Sin(2f * Mathf.PI * f * d) * Mathf.Exp(-d * 45f) * amps[i];
                }
                brown = Mathf.Clamp(brown + white() * 0.015f, -1f, 1f) * 0.997f;
                return s * 0.5f + brown * 0.25f;
            });
            return b.Reverb(0.9f, 0.45f, 0.45f).FinishLoop(0.5f, 0.6f);
        }

        /// <summary>Air pushed through ducting: band-limited rush with slow gusts and a faint whistle. Loops.</summary>
        private static float[] VentWind()
        {
            var b = new SfxBuffer(10f, 64);
            float low = 0f, band = 0f;
            b.Custom((t, white) =>
            {
                float gust = 0.55f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 5f) + 0.15f * Mathf.Sin(2f * Mathf.PI * t / 2.5f + 1f);
                float w = white();
                low += (w - low) * 0.06f;        // crude low-pass
                band += (low - band) * 0.25f;     // and a softer second pole
                float whistle = 0.04f * Mathf.Sin(2f * Mathf.PI * (610f + 25f * Mathf.Sin(2f * Mathf.PI * t / 3f)) * t) * gust;
                return (low - band * 0.5f) * 2.2f * gust + whistle;
            });
            for (int i = 0; i < 4; i++) b.LowPass(480f); // otherwise the rush is heard as static
            return b.FinishLoop(1f, 0.6f);
        }

        /// <summary>A deep, uneasy drone for dark rooms (two detuned low tones beating). Loops.</summary>
        // ---------------------------------------------------------------- Phase 13 music

        private const float TwoPi = Mathf.PI * 2f;

        /// <summary>
        /// Dread bed (calm layer, also the menu): no melody, nothing in tune. A sub-bass drone that
        /// beats against itself, a tritone that drifts flat and sharp, cold air, bowed-metal
        /// scrapes, far-off impacts, sucked-in reverse swells and a faint ghost whistle, all in a
        /// huge dark hall.
        /// </summary>
        private static float[] Dread(int seed, float root, float loop)
        {
            const float fade = 3f;
            var b = new SfxBuffer(loop + fade, seed);
            float p1 = 0f, p2 = 0f, p3 = 0f, p4 = 0f, p5 = 0f, m1 = 0f, m2 = 0f, brown = 0f, air = 0f;
            float total = loop + fade;
            b.Custom((t, white) =>
            {
                float slow = Mathf.Sin(TwoPi * t / loop);
                p1 += TwoPi * root * (1f + 0.004f * slow) / SfxBuffer.Rate;
                p2 += TwoPi * root * 1.0063f / SfxBuffer.Rate;                                       // slow beating
                p3 += TwoPi * root * 2.828f * (1f - 0.006f * Mathf.Sin(TwoPi * t * 2f / loop)) / SfxBuffer.Rate; // tritone, drifting
                p4 += TwoPi * root * 2.12f * (1f + 0.003f * Mathf.Sin(TwoPi * t * 3f / loop + 1f)) / SfxBuffer.Rate;
                p5 += TwoPi * (1318f + 45f * Mathf.Sin(TwoPi * 0.21f * t) + 12f * Mathf.Sin(TwoPi * 5.3f * t)) / SfxBuffer.Rate;
                float sub = (Mathf.Sin(p1) + Mathf.Sin(p2)) * 0.13f;
                // Audible on small speakers too: two notes a semitone apart, rubbing, swelling in and out.
                m1 += TwoPi * root * 4f * (1f + 0.003f * Mathf.Sin(TwoPi * t * 2f / loop)) / SfxBuffer.Rate;
                m2 += TwoPi * root * 4.24f / SfxBuffer.Rate;
                float midSwell = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(TwoPi * t / loop - 0.8f), 2f);
                float mid = (Mathf.Sin(m1) + 0.45f * Mathf.Sin(2f * m1) + 0.8f * Mathf.Sin(m2) + 0.35f * Mathf.Sin(2f * m2)) * 0.14f * midSwell;
                sub += mid;
                float tritone = (Mathf.Sin(p3) + 0.4f * Mathf.Sin(2f * p3)) * 0.1f * (0.45f + 0.55f * Mathf.Sin(TwoPi * t * 2f / loop - 1.2f));
                float upper = (Mathf.Sin(2f * p4) + 0.4f * Mathf.Sin(p4 * 4.02f)) * 0.06f * Mathf.Max(0f, Mathf.Sin(TwoPi * t / loop + 2f));
                float ghostEnv = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(TwoPi * t * 2f / loop + 0.4f)), 6f);
                float ghost = Mathf.Sin(p5) * 0.03f * ghostEnv;
                brown = Mathf.Clamp(brown + white() * 0.02f, -1f, 1f) * 0.998f;
                air += (white() - air) * 0.02f;
                float wind = (brown * 0.18f + air * 0.4f) * (0.55f + 0.45f * Mathf.Sin(TwoPi * t * 3f / loop));
                float end = Mathf.Clamp01((total - t) / 0.5f);
                return (sub + tritone + upper + ghost + wind) * end;
            });
            // Bowed metal: very narrow noise bands, like something dragged along a railing far away.
            for (int i = 0; i < 3; i++)
            {
                float at = b.Rand(0.5f, loop - 6f), f = b.Rand(480f, 1100f);
                b.Sweep(at, b.Rand(3.5f, 6f), f, f * b.Rand(0.88f, 0.96f), 60f, 0.55f);
                b.Sweep(at + 0.2f, 4f, f * 1.51f, f * 1.43f, 60f, 0.25f);
            }
            // Far-off impacts.
            for (int i = 0; i < 2; i++)
            {
                float at = b.Rand(1f, loop - 3f);
                b.Tone(at, 2.5f, 58f, 34f, 0.003f, 0.9f, 0.5f).Ring(at, 3f, new[] { 97f, 233f, 411f }, 1.6f, 0.12f);
            }
            // Reverse swells: a reverberated hit played backwards, sucking in.
            for (int i = 0; i < 2; i++)
            {
                var swell = new SfxBuffer(3.5f, seed + 10 + i).Ring(0f, 3f, new[] { root * 4.24f, root * 6.7f, root * 9.1f }, 1.4f, 0.6f)
                    .Noise(0f, 0.5f, 0.001f, 0.3f, 0.4f, 200f, 3000f).Reverb(0.9f, 0.4f, 0.7f);
                float end = b.Rand(5f, loop - 1f);
                b.Mix(end - 3.5f, swell.Data, 0.35f, reverse: true);
            }
            return b.LowPass(5200f).Reverb(0.93f, 0.45f, 0.42f).FinishLoop(fade, 0.7f);
        }

        private static float[] MusicCalm() => Dread(150, 36.7f, 32f);
        private static float[] MusicMenu() => Dread(153, 32.7f, 40f);

        /// <summary>
        /// Tension layer: an uneven heartbeat that keeps speeding up and catching, a trembling
        /// cluster of strings a semitone apart, irregular ticking and rising breaths (20 s loop).
        /// </summary>
        private static float[] MusicTension()
        {
            const float loop = 20f, fade = 1.5f;
            var b = new SfxBuffer(loop + fade, 151);
            float t0 = 0.2f;
            while (t0 < loop + fade - 0.6f)
            {
                float vel = b.Rand(0.75f, 1f);
                b.Tone(t0, 0.32f, 62f, 32f, 0.004f, 0.11f, 0.5f * vel).Tone(t0, 0.12f, 150f, 85f, 0.002f, 0.035f, 0.3f * vel).Noise(t0, 0.08f, 0.002f, 0.03f, 0.2f * vel, 60f, 400f);
                b.Tone(t0 + 0.2f, 0.28f, 55f, 30f, 0.004f, 0.09f, 0.45f * vel);
                float progress = t0 / loop;
                t0 += Mathf.Lerp(1.05f, 0.7f, progress) * b.Rand(0.9f, 1.15f) + (b.Rand(0f, 1f) < 0.12f ? 0.45f : 0f); // skips a beat sometimes
            }
            float[] cluster = { 146.8f, 155.6f, 207.7f, 220f, 293.7f };
            var phases = new float[cluster.Length];
            float tremRate = 5.5f, tremPhase = 0f;
            b.Custom((t, white) =>
            {
                tremRate = 5.5f + 3f * Mathf.Sin(TwoPi * t / 7f) * Mathf.Sin(TwoPi * t / 3.1f);
                tremPhase += TwoPi * tremRate / SfxBuffer.Rate;
                float trem = 0.6f + 0.4f * Mathf.Sin(tremPhase);
                float swell = Mathf.Pow(0.5f - 0.5f * Mathf.Cos(TwoPi * t / loop), 1.5f);
                float s = 0f;
                for (int k = 0; k < cluster.Length; k++)
                {
                    float vib = 1f + 0.004f * Mathf.Sin(TwoPi * (4.7f + k * 0.6f) * t + k);
                    phases[k] += TwoPi * cluster[k] * vib / SfxBuffer.Rate;
                    float p = phases[k];
                    s += Mathf.Sin(p) + 0.5f * Mathf.Sin(2f * p) + 0.33f * Mathf.Sin(3f * p) + 0.2f * Mathf.Sin(4f * p); // bowed-ish
                }
                float rumble = Mathf.Sin(TwoPi * 30.9f * t) * 0.05f;
                return s * 0.05f * trem * (0.3f + 0.7f * swell) + rumble;
            });
            for (int i = 0; i < 26; i++) b.Click(b.Rand(0f, loop), b.Rand(1800f, 3200f), b.Rand(0.05f, 0.14f));
            b.Sweep(4f, 6f, 200f, 1400f, 4f, 0.35f).Sweep(13f, 6f, 240f, 1700f, 4f, 0.35f);
            return b.LowPass(7000f).Reverb(0.85f, 0.5f, 0.35f).FinishLoop(fade, 0.75f);
        }

        /// <summary>
        /// Chase layer: no beat to tap along to. Heavy uneven impacts, a frantic tremolo of
        /// clashing strings climbing in pitch, a distorted sub pulse and screeching metal (16 s loop).
        /// </summary>
        private static float[] MusicChase()
        {
            const float loop = 16f, fade = 0.6f;
            var b = new SfxBuffer(loop + fade, 152);
            float[] pattern = { 0f, 0.38f, 0.95f, 1.2f, 1.9f, 2.6f, 2.85f, 3.3f };
            for (float bar = 0f; bar < loop + fade - 0.5f; bar += 4f)
                foreach (float off in pattern)
                {
                    float t = bar + off + b.Rand(-0.03f, 0.03f);
                    if (t > loop + fade - 0.5f) break;
                    float v = b.Rand(0.65f, 1f);
                    b.Tone(t, 0.7f, 75f, 28f, 0.002f, 0.22f, 0.6f * v).Tone(t, 0.2f, 180f, 90f, 0.001f, 0.05f, 0.35f * v).Noise(t, 0.3f, 0.001f, 0.08f, 0.45f * v, 80f, 1500f);
                }
            for (int i = 0; i < 4; i++)
            {
                float t = b.Rand(0.5f, loop - 1.5f);
                b.Ring(t, 1.6f, new[] { 311f, 744f, 1183f, 1777f }, 0.7f, 0.22f); // metal slams
            }
            float[] cluster = { 293.7f, 311.1f, 415.3f, 440f, 587.3f, 622.3f };
            var phases = new float[cluster.Length];
            float subPhase = 0f;
            b.Custom((t, white) =>
            {
                float rise = Mathf.Pow(2f, (t / loop) * 0.25f); // creeps up a minor third over the loop
                float trem = Mathf.Abs(Mathf.Sin(TwoPi * 7f * t));
                float s = 0f;
                for (int k = 0; k < cluster.Length; k++)
                {
                    phases[k] += TwoPi * cluster[k] * rise * (1f + 0.006f * Mathf.Sin(TwoPi * 6f * t + k)) / SfxBuffer.Rate;
                    float p = phases[k];
                    s += Mathf.Sin(p) + 0.6f * Mathf.Sin(2f * p) + 0.35f * Mathf.Sin(3f * p);
                }
                subPhase += TwoPi * 41.2f / SfxBuffer.Rate;
                float pulse = Mathf.Repeat(t, 0.27f) < 0.16f ? 1f : 0.25f;
                float sub = Mathf.Clamp(Mathf.Sin(subPhase) * 2.2f, -1f, 1f) * 0.1f * pulse + Mathf.Clamp(Mathf.Sin(subPhase * 2f) * 2f, -1f, 1f) * 0.06f * pulse;
                return s * 0.06f * (0.5f + 0.5f * trem) + sub;
            });
            b.Sweep(2f, 2.5f, 3200f, 1400f, 12f, 0.3f).Sweep(9f, 3f, 2600f, 4200f, 12f, 0.3f).Sweep(13.5f, 2f, 3600f, 1800f, 12f, 0.25f);
            return b.Saturate(1.6f).LowPass(9000f).Reverb(0.7f, 0.5f, 0.25f).FinishLoop(fade, 0.8f);
        }

        /// <summary>A jump stinger: a slammed low cluster, a booming drop and a screech, with a long dark tail.</summary>
        private static float[] Stinger(int seed, float pitch)
        {
            return new SfxBuffer(4.5f, seed)
                .Noise(0f, 0.6f, 0.001f, 0.2f, 0.8f, 60f, 6000f)
                .Tone(0f, 2.2f, 80f * pitch, 24f, 0.002f, 0.8f, 1f)
                .Ring(0f, 3.5f, new[] { 116.5f * pitch, 123.5f * pitch, 174.6f * pitch, 246.9f * pitch, 349f * pitch }, 1.4f, 0.5f)
                .Sweep(0.05f, 1.8f, 2400f * pitch, 700f, 14f, 0.5f)
                .Saturate(1.4f).Reverb(0.9f, 0.45f, 0.4f)
                .Finish(0.95f);
        }

        /// <summary>A distant human-like wail: a wavering voice through a throat formant, smeared by the halls.</summary>
        private static float[] Wail(int seed, float pitch, float length)
        {
            var b = new SfxBuffer(length + 2.5f, seed);
            float phase = 0f, lp = 0f, bp = 0f;
            b.Custom((t, white) =>
            {
                if (t > length) return 0f;
                float u = t / length;
                float f = pitch * (1f + 0.25f * Mathf.Sin(Mathf.PI * u) - 0.18f * u) * (1f + 0.025f * Mathf.Sin(TwoPi * 5.2f * t));
                phase += f / SfxBuffer.Rate;
                float saw = (Mathf.Repeat(phase, 1f) * 2f - 1f) + white() * 0.15f;
                const float formant = 0.12f; // crude band-pass around a vowel
                lp += formant * bp;
                float hp = saw - lp - 0.25f * bp;
                bp += formant * hp;
                float env = Mathf.Sin(Mathf.PI * u);
                return bp * env * env * 0.5f;
            });
            return b.LowPass(2400f).Reverb(0.95f, 0.55f, 0.65f).Finish(0.8f);
        }

        /// <summary>Something heavy dragged across concrete, far off.</summary>
        private static float[] Drag(int seed)
        {
            var b = new SfxBuffer(5f, seed);
            for (int i = 0; i < 3; i++)
            {
                float at = 0.2f + i * 1.3f + b.Rand(0f, 0.3f);
                b.Noise(at, 1.1f, 0.25f, 0.6f, 0.7f, 80f, 1400f).Sweep(at, 1.1f, 300f, 220f, 8f, 0.3f)
                    .Tone(at + 1f, 0.3f, 70f, 45f, 0.003f, 0.1f, 0.5f);
            }
            return b.LowPass(1800f).Reverb(0.9f, 0.5f, 0.55f).Finish(0.75f);
        }

        private static float[] LowDrone()
        {
            var b = new SfxBuffer(12f, 65);
            float brown = 0f;
            b.Custom((t, white) =>
            {
                float s = Mathf.Sin(2f * Mathf.PI * 41f * t) + Mathf.Sin(2f * Mathf.PI * 41.7f * t)
                          + 0.4f * Mathf.Sin(2f * Mathf.PI * 123.3f * t) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 6f));
                brown = Mathf.Clamp(brown + white() * 0.02f, -1f, 1f) * 0.998f;
                return s * 0.25f + brown * 0.35f;
            });
            return b.FinishLoop(1.5f, 0.6f);
        }

        /// <summary>Distant metal settling: a slow low groan and a ring.</summary>
        private static float[] MetalCreak(int seed)
        {
            var b = new SfxBuffer(2.2f, seed);
            float f = b.Rand(160f, 260f);
            return b.Sweep(0f, 1.4f, f * 2f, f * 3.2f, 6f, 0.5f).Tone(0f, 1.4f, f, f * 0.8f, 0.3f, 0.5f, 0.35f)
                .Ring(0.9f, 1.2f, new[] { f * 2.7f, f * 6.1f }, 0.4f, 0.12f).Finish(0.6f);
        }

        /// <summary>Fluorescent-style 100 Hz buzz with a little crackle. Loops every 3 s.</summary>
        private static float[] LampBuzz()
        {
            var b = new SfxBuffer(3.1f, 62);
            b.Custom((t, white) =>
            {
                float s = 0f;
                for (int k = 1; k <= 12; k++) s += Mathf.Sin(2f * Mathf.PI * 100f * k * t) / (k % 2 == 1 ? k : k * 2f);
                float flutter = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                float crackle = Mathf.Abs(white()) > 0.995f ? white() * 0.8f : 0f;
                return s * 0.25f * flutter + crackle * 0.3f;
            });
            return b.FinishLoop(0.1f, 0.6f);
        }

        // ============================================================================
        // Assignment (only empty slots)
        // ============================================================================

        private static int AssignFootsteps()
        {
            var library = AssetDatabase.LoadAssetAtPath<FootstepLibrary>(SettingsDir + "/FootstepLibrary.asset");
            if (library == null) return 0;

            int filled = 0;
            var so = new SerializedObject(library);
            SerializedProperty surfaces = so.FindProperty("surfaces");
            foreach (SurfaceType type in Enum.GetValues(typeof(SurfaceType)))
            {
                SerializedProperty entry = null;
                for (int i = 0; i < surfaces.arraySize; i++)
                {
                    SerializedProperty e = surfaces.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("surface").enumValueIndex == (int)type) { entry = e; break; }
                }
                if (entry == null)
                {
                    surfaces.arraySize++;
                    entry = surfaces.GetArrayElementAtIndex(surfaces.arraySize - 1);
                    entry.FindPropertyRelative("surface").enumValueIndex = (int)type;
                    entry.FindPropertyRelative("volume").floatValue = 0.7f;
                    entry.FindPropertyRelative("footsteps").arraySize = 0;
                    entry.FindPropertyRelative("landings").arraySize = 0;
                }

                string name = type.ToString();
                filled += FillArray(entry.FindPropertyRelative("footsteps"), Clips("Footsteps/" + name, 4));
                filled += FillArray(entry.FindPropertyRelative("landings"), new[] { Clip("Footsteps/" + name + "_Land") });
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            return filled;
        }

        /// <summary>
        /// Writes any missing sound files and fills empty enemy sound slots. Called by the
        /// Phase 4 builder so enemies have sounds right away. Returns slots filled.
        /// </summary>
        public static int FillEnemySounds()
        {
            WriteMissingFiles();
            return AssignEnemies();
        }

        private static int AssignEnemies()
        {
            int filled = 0;
            foreach (string type in new[] { "Crawler", "Stalker", "Brute" })
            {
                var data = AssetDatabase.LoadAssetAtPath<EnemyData>(SettingsDir + "/Enemies/" + type + ".asset");
                if (data == null) continue;
                string p = "Enemies/" + type;
                if (type == "Brute" && data.idleClips != null && data.idleClips.Any(c => c != null && c.name.StartsWith("Stalker")))
                    data.idleClips = data.alertClips = data.attackClips = data.hurtClips = data.deathClips = data.footstepClips = null; // has its own voice now
                if (data.alertClips != null && data.alertClips.Length == 1) data.alertClips = null;                                  // two of them now
                filled += FillArray(ref data.idleClips, Clips(p + "_Idle", 3));
                filled += FillArray(ref data.alertClips, Clips(p + "_Alert", 2));
                filled += FillArray(ref data.attackClips, Clips(p + "_Attack", 2));
                filled += FillArray(ref data.hurtClips, Clips(p + "_Hurt", 2));
                filled += FillArray(ref data.deathClips, Clips(p + "_Death", 1));
                filled += FillArray(ref data.footstepClips, Clips(p + "_Step", 3));
                EditorUtility.SetDirty(data);
            }
            return filled;
        }

        private static int AssignFlashlight()
        {
            var fs = AssetDatabase.LoadAssetAtPath<FlashlightSettings>(SettingsDir + "/FlashlightSettings.asset");
            if (fs == null) return 0;
            int filled = 0;
            filled += Fill(ref fs.toggleOnClip, Clip("Player/Flashlight_On"));
            filled += Fill(ref fs.toggleOffClip, Clip("Player/Flashlight_Off"));
            filled += Fill(ref fs.emptyClickClip, Clip("Player/Flashlight_Empty"));
            filled += Fill(ref fs.batteryDeadClip, Clip("Player/Flashlight_BatteryDead"));
            EditorUtility.SetDirty(fs);
            return filled;
        }

        private static int AssignWeapons()
        {
            int filled = 0;
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponData>(SettingsDir + "/Weapons/Pistol.asset");
            if (pistol != null)
            {
                filled += FillArray(ref pistol.fireClips, Clips("Weapons/Pistol_Fire", 3));
                filled += Fill(ref pistol.dryFireClip, Clip("Weapons/Pistol_Dry"));
                filled += Fill(ref pistol.reloadStartClip, Clip("Weapons/Pistol_MagOut"));
                filled += Fill(ref pistol.reloadEndClip, Clip("Weapons/Pistol_MagInSlide"));
                filled += Fill(ref pistol.equipClip, Clip("Weapons/Pistol_Equip"));
                EditorUtility.SetDirty(pistol);
            }

            var shotgun = AssetDatabase.LoadAssetAtPath<WeaponData>(SettingsDir + "/Weapons/Shotgun.asset");
            if (shotgun != null)
            {
                filled += FillArray(ref shotgun.fireClips, Clips("Weapons/Shotgun_Fire", 2));
                filled += Fill(ref shotgun.dryFireClip, Clip("Weapons/Shotgun_Dry"));
                filled += Fill(ref shotgun.reloadStartClip, Clip("Weapons/Shotgun_ReloadStart"));
                filled += Fill(ref shotgun.reloadInsertClip, Clip("Weapons/Shotgun_Insert"));
                filled += Fill(ref shotgun.reloadEndClip, Clip("Weapons/Shotgun_Pump"));
                filled += Fill(ref shotgun.equipClip, Clip("Weapons/Shotgun_Equip"));
                EditorUtility.SetDirty(shotgun);
            }

            var pipe = AssetDatabase.LoadAssetAtPath<WeaponData>(SettingsDir + "/Weapons/Pipe.asset");
            if (pipe != null)
            {
                filled += FillArray(ref pipe.fireClips, Clips("Weapons/Pipe_Swing", 2));
                filled += Fill(ref pipe.meleeHitWorldClip, Clip("Weapons/Pipe_HitWorld"));
                filled += Fill(ref pipe.meleeHitFleshClip, Clip("Weapons/Pipe_HitFlesh"));
                filled += Fill(ref pipe.equipClip, Clip("Weapons/Pipe_Equip"));
                EditorUtility.SetDirty(pipe);
            }
            return filled;
        }

        private static int AssignPickups()
        {
            int filled = 0;
            filled += PrefabClip<BatteryPickup>(PrefabsDir + "/BatteryPickup.prefab", "pickupClip", Clip("Pickups/Battery"));
            filled += PrefabClip<AmmoPickup>(PrefabsDir + "/Pickups/Ammo_Pistol.prefab", "pickupClip", Clip("Pickups/Ammo"));
            filled += PrefabClip<AmmoPickup>(PrefabsDir + "/Pickups/Ammo_Shells.prefab", "pickupClip", Clip("Pickups/Ammo"));
            filled += PrefabClip<MedkitPickup>(PrefabsDir + "/Pickups/Medkit.prefab", "pickupClip", Clip("Pickups/Medkit"));
            return filled;
        }

        /// <summary>Adds a 3D AudioSource to each impact prefab; PooledEffect plays it on every spawn.</summary>
        private static int AssignImpacts()
        {
            int filled = 0;
            filled += ImpactAudio(PrefabsDir + "/Effects/Impact_Concrete.prefab", Clip("Impacts/Concrete"), 0.55f);
            filled += ImpactAudio(PrefabsDir + "/Effects/Impact_Metal.prefab", Clip("Impacts/Metal"), 0.5f);
            filled += ImpactAudio(PrefabsDir + "/Effects/Impact_Water.prefab", Clip("Impacts/Water"), 0.6f);
            filled += ImpactAudio(PrefabsDir + "/Effects/Impact_Flesh.prefab", Clip("Impacts/Flesh"), 0.7f);
            return filled;
        }

        private static int ImpactAudio(string path, AudioClip clip, float volume)
        {
            if (clip == null || AssetDatabase.LoadAssetAtPath<PooledEffect>(path) == null) return 0;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var source = root.GetComponent<AudioSource>();
                if (source != null && source.clip != null) return 0;
                if (source == null) source = root.AddComponent<AudioSource>();
                source.clip = clip;
                source.playOnAwake = false;
                source.volume = volume;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1f;
                source.maxDistance = 25f;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return 1;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int AssignBreathing()
        {
            string path = PrefabsDir + "/Player.prefab";
            if (!File.Exists(path)) return 0;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var breathing = root.GetComponentInChildren<PlayerBreathing>(true);
                if (breathing == null) return 0;
                var so = new SerializedObject(breathing);
                SerializedProperty slot = so.FindProperty("breathingLoop");
                if (slot.objectReferenceValue != null) return 0;
                slot.objectReferenceValue = Clip("Player/BreathingLoop");
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return 1;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>A quiet facility hum everywhere, and a 3D buzz on every corridor lamp.</summary>
        private static int BuildSceneAudio()
        {
            int added = 0;
            GameObject ambience = GameObject.Find("Ambience");
            if (ambience == null)
            {
                ambience = new GameObject("Ambience");
                var source = ambience.AddComponent<AudioSource>();
                source.clip = Clip("Ambience/FacilityHum");
                source.loop = true;
                source.playOnAwake = true;
                source.spatialBlend = 0f;
                source.volume = 0.35f;
                added++;
            }

            AudioClip buzz = Clip("Ambience/LampBuzz");
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>())
            {
                if (!light.name.StartsWith("Light_") || light.transform.Find("Buzz") != null) continue;
                var go = new GameObject("Buzz");
                go.transform.SetParent(light.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.clip = buzz;
                source.loop = true;
                source.playOnAwake = true;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 0.5f;
                source.maxDistance = 7f;
                source.volume = 0.25f;
                source.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
                added++;
            }
            return added;
        }

        // ============================================================================
        // Helpers
        // ============================================================================

        private static int Fill(ref AudioClip slot, AudioClip clip)
        {
            if (slot != null || clip == null) return 0;
            slot = clip;
            return 1;
        }

        private static int FillArray(ref AudioClip[] slot, AudioClip[] clips)
        {
            if ((slot != null && slot.Length > 0 && slot[0] != null) || clips.Length == 0) return 0;
            slot = clips;
            return 1;
        }

        private static int FillArray(SerializedProperty array, AudioClip[] clips)
        {
            if (array.arraySize > 0 && array.GetArrayElementAtIndex(0).objectReferenceValue != null) return 0;
            int count = 0;
            foreach (AudioClip c in clips) if (c != null) count++;
            if (count == 0) return 0;

            array.arraySize = count;
            int i = 0;
            foreach (AudioClip c in clips)
                if (c != null) array.GetArrayElementAtIndex(i++).objectReferenceValue = c;
            return 1;
        }

        private static int PrefabClip<T>(string path, string field, AudioClip clip) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || clip == null) return 0;
            var component = prefab.GetComponent<T>();
            if (component == null) return 0;

            var so = new SerializedObject(component);
            SerializedProperty slot = so.FindProperty(field);
            if (slot == null || slot.objectReferenceValue != null) return 0;
            slot.objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(prefab);
            return 1;
        }
    }
}
