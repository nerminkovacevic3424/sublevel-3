using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.Surfaces;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Mixes the weapon sounds from real recordings (Audio/Recorded/Source, all CC0) and gives every
    /// weapon its own set. A gunshot is a close microphone, a distant one for the echo, and some low end.
    /// Raise Version after changing a recipe.
    /// </summary>
    public static class WeaponSounds
    {
        private const int Version = 5;
        private const string SourceDir = "Assets/_Project/Audio/Recorded/Source";
        private const string OutDir = "Assets/_Project/Audio/Recorded/Weapons";
        private const string DataDir = "Assets/_Project/Settings/Weapons";

        /// <summary>One recording inside a mix.</summary>
        internal struct Layer
        {
            public string file;
            public float at, from, length, gain, pitch, low, high; // low/high = cut everything below/above (Hz), 0 = off
        }

        internal sealed class Mix
        {
            public float seconds, drive, room, peak;
            public Layer[] layers;
            public Action<SfxBuffer> extra; // synthesised part, same in both ears
        }

        internal static readonly Dictionary<string, float[][]> cache = new Dictionary<string, float[][]>();

        internal static Layer L(string file, float at = 0f, float gain = 1f, float pitch = 1f, float from = 0f, float length = 9f, float low = 0f, float high = 0f) =>
            new Layer { file = file, at = at, gain = gain, pitch = pitch, from = from, length = length, low = low, high = high };

        private static Mix M(float seconds, float peak, params Layer[] layers) =>
            new Mix { seconds = seconds, peak = peak, drive = 1f, room = 0f, layers = layers };

        private static Mix Shot(float seconds, float drive, float room, Action<SfxBuffer> thump, params Layer[] layers) =>
            new Mix { seconds = seconds, peak = 0.97f, drive = drive, room = room, extra = thump, layers = layers };

        private static Mix Hit(float seconds, float peak, Action<SfxBuffer> synth, params Layer[] layers) =>
            new Mix { seconds = seconds, peak = peak, drive = 1f, room = 0.04f, extra = synth, layers = layers };

        private static Dictionary<string, Mix> Recipes()
        {
            var r = new Dictionary<string, Mix>();
            for (int i = 1; i <= 2; i++)
            {
                // Pistol: short and sharp.
                r["Pistol_Fire_" + i] = Shot(1.1f, 4.5f, 0.1f, b => b.Tone(0f, 0.12f, 150f, 60f, 0.001f, 0.035f, 0.5f),
                    L("Pistol_Close_" + i), L("Pistol_Far_" + (3 - i), 0.004f, 0.5f));
                // Revolver: slowed down for weight, long echo.
                r["Revolver_Fire_" + i] = Shot(1.9f, 3.4f, 0.16f, b => b.Tone(0f, 0.3f, 110f, 38f, 0.001f, 0.09f, 0.8f),
                    L("Revolver_Close_" + i, 0f, 1f, 0.8f), L("Revolver_Far_" + (3 - i), 0.006f, 0.8f, 0.78f));
                // Shotgun: a wide blast, then the pump.
                r["Shotgun_Fire_" + i] = Shot(1.8f, 3.8f, 0.14f, b => b.Tone(0f, 0.35f, 85f, 32f, 0.001f, 0.11f, 1f),
                    L("Shotgun_Close_" + i, 0f, 1f, 0.92f), L("Shotgun_Far_" + i, 0.005f, 0.9f, 0.9f), L("Shotgun_Cock", 0.2f, 0.12f));
                // Pipe rings, the axe bites: see below.
            }
            // SMG: dry and quick, so eleven a second stay separate.
            for (int i = 1; i <= 3; i++)
                r["Smg_Fire_" + i] = Shot(0.65f, 5f, 0.05f, b => b.Tone(0f, 0.08f, 190f, 80f, 0.001f, 0.02f, 0.35f),
                    L("Smg_Close_" + i, 0f, 1f, 1.06f), L("Smg_Far_" + i, 0.003f, 0.35f, 1.06f));
            // Assault rifle: harder and deeper than the SMG, with the shotgun's echo behind it.
            for (int i = 1; i <= 3; i++)
                r["Rifle_Fire_" + i] = Shot(0.95f, 5f, 0.09f, b => b.Tone(0f, 0.14f, 150f, 52f, 0.001f, 0.04f, 0.75f),
                    L("Smg_Close_" + i, 0f, 1f, 0.82f), L("Revolver_Close_" + (1 + i % 2), 0f, 0.45f, 1.25f, 0f, 0.25f), L("Shotgun_Far_" + (1 + i % 2), 0.004f, 0.4f, 1.15f));
            // Flare gun: a hollow "thoomp" and a burning hiss that flies away.
            r["Flare_Fire_1"] = Shot(1.6f, 1.8f, 0.12f, b =>
                {
                    b.Tone(0f, 0.25f, 210f, 75f, 0.002f, 0.07f, 1f);
                    b.Noise(0.03f, 1.5f, 0.03f, 0.45f, 0.4f, 1200f, 6500f);
                },
                L("Shotgun_Far_2", 0f, 0.6f, 1.35f, 0f, 0.5f, 0f, 900f));

            r["Pistol_Dry"] = M(0.2f, 0.6f, L("Single_Bullet", 0f, 1f, 1.5f));
            r["Pistol_MagOut"] = M(0.45f, 0.75f, L("Handgun_Reload_A", 0f, 1f, 1f, 0.05f, 0.4f));
            r["Pistol_MagIn"] = M(0.35f, 0.85f, L("Clip_Load_2", 0f, 1f, 1f));
            r["Pistol_Slide"] = M(0.5f, 0.9f, L("Handgun_Reload_B", 0f, 1f, 1.05f, 0.95f, 0.5f));
            r["Pistol_Equip"] = M(0.35f, 0.6f, L("Handgun_Reload_B", 0f, 1f, 1.1f, 0.5f, 0.35f));

            r["Revolver_Dry"] = M(0.25f, 0.65f, L("Shotgun_Cock", 0f, 1f, 1.7f, 0f, 0.12f));
            r["Revolver_Open"] = M(0.6f, 0.75f, L("lock_open_01", 0f, 1f, 1.25f, 0f, 0.6f, 200f));
            r["Revolver_Load"] = M(0.6f, 0.8f, L("Single_Bullet", 0f, 1f, 1.2f), L("Single_Bullet", 0.13f, 0.8f, 1.3f), L("Single_Bullet", 0.25f, 0.9f, 1.15f));
            r["Revolver_Close"] = M(0.5f, 0.9f, L("Clip_Load_1", 0f, 1f, 0.9f), L("metal_close_01", 0.02f, 0.4f, 1.6f, 0f, 0.35f, 300f));
            r["Revolver_Equip"] = M(0.4f, 0.6f, L("metal_close_01", 0f, 1f, 1.3f, 0f, 0.35f, 200f));

            r["Shotgun_Dry"] = M(0.25f, 0.65f, L("Single_Bullet", 0f, 1f, 0.8f));
            r["Shotgun_ReloadStart"] = M(0.4f, 0.65f, L("Clip_Load_1", 0f, 1f, 0.7f));
            r["Shotgun_Insert"] = M(0.45f, 0.85f, L("Shell_Subsequent_Shells", 0f, 1f, 1f, 0f, 0.42f));
            r["Shotgun_Pump"] = M(0.6f, 0.95f, L("Shotgun_Cock", 0f, 1f, 0.95f));
            r["Shotgun_Equip"] = M(0.6f, 0.7f, L("Shell_Rack", 0f, 1f, 0.95f, 0f, 0.6f));

            r["Smg_Dry"] = M(0.2f, 0.65f, L("Clip_Load_2", 0f, 1f, 1.6f, 0f, 0.15f));
            r["Smg_MagOut"] = M(0.5f, 0.75f, L("Rifle_Reload", 0f, 1f, 1f, 0.1f, 0.45f));
            r["Smg_MagIn"] = M(0.35f, 0.9f, L("Clip_Load_1", 0f, 1f, 1.05f), L("metal_hit_05", 0f, 0.15f, 1.4f, 0f, 0.15f, 300f));
            r["Smg_Bolt"] = M(0.6f, 0.9f, L("Rifle_Reload", 0f, 1f, 1f, 1f, 0.6f));
            r["Smg_Equip"] = M(0.45f, 0.6f, L("Rifle_Reload", 0f, 1f, 1.15f, 1.12f, 0.45f));

            r["Rifle_Dry"] = M(0.2f, 0.65f, L("Clip_Load_1", 0f, 1f, 1.7f, 0f, 0.15f));
            r["Rifle_MagOut"] = M(0.55f, 0.8f, L("Rifle_Reload", 0f, 1f, 0.88f, 0.1f, 0.45f));
            r["Rifle_MagIn"] = M(0.4f, 0.9f, L("Clip_Load_2", 0f, 1f, 0.85f), L("metal_hit_05", 0f, 0.2f, 1.2f, 0f, 0.15f, 250f));
            r["Rifle_Bolt"] = M(0.65f, 0.95f, L("Rifle_Reload", 0f, 1f, 0.86f, 1f, 0.6f));
            r["Rifle_Equip"] = M(0.5f, 0.6f, L("Rifle_Reload", 0f, 1f, 0.95f, 1.12f, 0.45f));

            r["Flare_Dry"] = M(0.25f, 0.6f, L("metal_hit_01", 0f, 1f, 1.8f, 0f, 0.15f, 400f));
            r["Flare_Open"] = M(0.55f, 0.75f, L("metal_open_01", 0f, 1f, 1.3f, 0f, 0.5f, 150f));
            r["Flare_Load"] = M(0.3f, 0.75f, L("Single_Bullet", 0f, 1f, 0.65f));
            r["Flare_Close"] = M(0.4f, 0.85f, L("metal_close_01", 0f, 1f, 1.1f, 0f, 0.4f, 150f));
            r["Flare_Equip"] = M(0.35f, 0.55f, L("metal_open_01", 0f, 1f, 1.7f, 0f, 0.3f, 250f));

            r["Pipe_HitWorld"] = M(1.2f, 0.95f, L("metal_hit_03", 0f, 1f, 0.95f), L("metal_falling_01", 0.01f, 0.35f, 0.9f, 0f, 1f));
            // The same weapons on other materials. Concrete is mostly thud and grit, wood knocks, water slaps.
            r["Pipe_HitConcrete"] = Hit(0.7f, 0.95f, b => { b.Tone(0f, 0.12f, 170f, 70f, 0.001f, 0.035f, 0.9f); b.Noise(0f, 0.3f, 0.001f, 0.06f, 0.5f, 900f, 7000f); },
                L("metal_hit_01", 0f, 0.55f, 0.85f, 0f, 0.5f));
            r["Pipe_HitWood"] = Hit(0.6f, 0.95f, b => b.Tone(0f, 0.12f, 190f, 90f, 0.001f, 0.04f, 0.5f),
                L("wood_hit_02", 0f, 1f, 1.2f), L("metal_hit_05", 0f, 0.2f, 1.1f, 0f, 0.3f, 500f));
            r["Pipe_HitWater"] = Hit(0.8f, 0.8f, b => { b.Noise(0f, 0.6f, 0.004f, 0.13f, 1f, 350f, 4500f); b.Bubbles(0.08f, 0.45f, 12, 0.35f); });
            r["Axe_HitConcrete"] = Hit(0.7f, 0.95f, b => { b.Tone(0f, 0.15f, 120f, 50f, 0.001f, 0.05f, 1f); b.Noise(0f, 0.4f, 0.001f, 0.09f, 0.6f, 600f, 5500f); },
                L("metal_hit_05", 0f, 0.5f, 0.75f, 0f, 0.4f));
            r["Axe_HitMetal"] = Hit(1f, 0.95f, b => b.Tone(0f, 0.15f, 110f, 55f, 0.001f, 0.05f, 0.6f),
                L("metal_slam_01", 0f, 1f, 1.05f, 0f, 0.9f), L("metal_hit_03", 0f, 0.4f, 0.7f, 0f, 0.8f));
            r["Axe_HitWater"] = Hit(0.9f, 0.85f, b => { b.Noise(0f, 0.7f, 0.006f, 0.17f, 1f, 200f, 3000f); b.Bubbles(0.1f, 0.5f, 16, 0.4f); });

            // Empty shells on the floor.
            r["Casing_Small"] = Hit(0.4f, 0.7f, b => b.Ring(0f, 0.35f, new[] { 4700f, 6900f, 9300f }, 0.05f, 0.5f), L("Single_Bullet", 0f, 0.3f, 1.9f));
            r["Casing_Large"] = Hit(0.5f, 0.75f, b => b.Ring(0f, 0.45f, new[] { 3300f, 5200f, 7400f }, 0.075f, 0.5f), L("Single_Bullet", 0f, 0.35f, 1.5f));
            r["Casing_Shell"] = Hit(0.3f, 0.75f, b => { b.Tone(0f, 0.08f, 620f, 380f, 0.001f, 0.018f, 0.8f); b.Ring(0f, 0.2f, new[] { 2900f, 4300f }, 0.03f, 0.18f); });
            r["Pipe_Equip"] = M(0.5f, 0.5f, L("metal_hit_01", 0f, 1f, 1.15f, 0f, 0.5f));
            r["Axe_HitWorld"] = M(0.9f, 0.95f, L("wood_hit_02", 0f, 1f, 0.8f), L("wood_breaking_01", 0.01f, 0.6f, 0.9f, 0f, 0.7f), L("metal_slam_01", 0f, 0.45f, 0.85f, 0f, 0.5f));
            r["Axe_Equip"] = M(0.5f, 0.5f, L("wood_hit_02", 0f, 1f, 1.1f), L("metal_hit_05", 0.05f, 0.3f, 0.8f, 0f, 0.3f));
            return r;
        }

        /// <summary>Writes the mixes if they are out of date and hands them to the weapons. Returns the number of clips in use.</summary>
        internal static int Run()
        {
            RenderIfOutdated();
            Give("Pistol", "Pistol", 2, "Pistol_MagOut", "Pistol_MagIn", "Pistol_Slide", 0.66f, 0.84f);
            Give("Revolver", "Revolver", 2, "Revolver_Open", "Revolver_Load", "Revolver_Close", 0.6f, 0.85f);
            Give("Shotgun", "Shotgun", 2, "Shotgun_ReloadStart", "Shotgun_Insert", "Shotgun_Pump", 1f, 1f);
            Give("Smg", "Smg", 3, "Smg_MagOut", "Smg_MagIn", "Smg_Bolt", 0.66f, 0.82f);
            if (AssetDatabase.LoadAssetAtPath<WeaponData>($"{DataDir}/Rifle.asset") != null)
                Give("Rifle", "Rifle", 3, "Rifle_MagOut", "Rifle_MagIn", "Rifle_Bolt", 0.66f, 0.82f);
            Give("FlareGun", "Flare", 1, "Flare_Open", "Flare_Load", "Flare_Close", 0.68f, 0.85f);
            // The older "HitWorld" mixes are a ringing pipe and an axe in wood.
            Melee("Pipe", "Pipe", "Pipe_HitConcrete", "Pipe_HitWorld", "Pipe_HitWater", "Pipe_HitWood");
            Melee("FireAxe", "Axe", "Axe_HitConcrete", "Axe_HitMetal", "Axe_HitWater", "Axe_HitWorld");
            return CheckAllDifferent();
        }

        /// <summary>One mixed clip. The shells are built before the weapons get theirs, so this may have to mix first.</summary>
        internal static AudioClip Load(string name)
        {
            RenderIfOutdated();
            return Clip(name);
        }

        private static void RenderIfOutdated()
        {
            string stamp = OutDir + "/.version";
            Dictionary<string, Mix> recipes = Recipes();
            bool stale = !File.Exists(stamp) || File.ReadAllText(stamp) != Version.ToString();
            if (stale || recipes.Keys.Any(n => !File.Exists($"{OutDir}/{n}.wav")))
            {
                Directory.CreateDirectory(OutDir);
                cache.Clear();
                foreach (KeyValuePair<string, Mix> recipe in recipes) Render(recipe.Key, recipe.Value);
                cache.Clear();
                File.WriteAllText(stamp, Version.ToString());
                AssetDatabase.Refresh();
            }
        }

        private static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OutDir}/{name}.wav");
            if (clip == null) Debug.LogError("[Weapon sounds] Missing " + name);
            return clip;
        }

        private static void Give(string weapon, string prefix, int shots, string start, string insert, string end, float insertAt, float endAt)
        {
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>($"{DataDir}/{weapon}.asset");
            data.fireClips = Enumerable.Range(1, shots).Select(i => Clip($"{prefix}_Fire_{i}")).ToArray();
            data.dryFireClip = Clip(prefix + "_Dry");
            data.reloadStartClip = Clip(start);
            data.reloadInsertClip = Clip(insert);
            data.reloadEndClip = Clip(end);
            data.reloadInsertAt = insertAt;
            data.reloadEndAt = endAt;
            data.equipClip = Clip(prefix + "_Equip");
            EditorUtility.SetDirty(data);
        }

        /// <summary>Swings and flesh hits stay synthesised: they already differ per weapon.</summary>
        private static void Melee(string weapon, string prefix, string concrete, string metal, string water, string wood)
        {
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>($"{DataDir}/{weapon}.asset");
            data.meleeHitWorldClip = Clip(concrete);
            data.meleeSurfaceClips = new[]
            {
                new WeaponData.MeleeSurfaceSound { surface = SurfaceType.Metal, clip = Clip(metal) },
                new WeaponData.MeleeSurfaceSound { surface = SurfaceType.Water, clip = Clip(water) },
                new WeaponData.MeleeSurfaceSound { surface = SurfaceType.Wood, clip = Clip(wood) },
            };
            data.equipClip = Clip(prefix + "_Equip");
            EditorUtility.SetDirty(data);
        }

        private static int CheckAllDifferent()
        {
            var owner = new Dictionary<AudioClip, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponData", new[] { DataDir }))
            {
                var d = AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid));
                var clips = new List<AudioClip>(d.fireClips ?? new AudioClip[0])
                    { d.dryFireClip, d.reloadStartClip, d.reloadInsertClip, d.reloadEndClip, d.equipClip, d.meleeHitFleshClip, d.meleeHitWorldClip };
                if (d.meleeSurfaceClips != null) clips.AddRange(d.meleeSurfaceClips.Select(m => m.clip));
                foreach (AudioClip c in clips.Where(c => c != null).Distinct())
                {
                    if (owner.TryGetValue(c, out string other)) Debug.LogError($"[Weapon sounds] {c.name} is used by both {other} and {d.name}.");
                    owner[c] = d.name;
                }
            }
            return owner.Count;
        }

        // ============================================================================ mixing

        internal static void Render(string name, Mix mix, string folder = OutDir)
        {
            var ears = new float[2][];
            for (int ear = 0; ear < 2; ear++)
            {
                var b = new SfxBuffer(mix.seconds, 7);
                foreach (Layer layer in mix.layers)
                    b.Mix(layer.at, Prepare(layer, ear), layer.gain);
                mix.extra?.Invoke(b);
                ears[ear] = b.Data;
            }
            Level(ears, 1f);
            for (int ear = 0; ear < 2; ear++)
            {
                var b = new SfxBuffer(mix.seconds, 7);
                b.Mix(0f, ears[ear], 1f);
                if (mix.drive > 1f) { Thicken(b.Data, mix.seconds < 1.2f ? 0.72f : 0.5f); b.Saturate(mix.drive); }
                if (mix.room > 0f) b.Reverb(0.45f, 0.5f, mix.room);
                ears[ear] = b.Data;
                int fade = Mathf.Min(ears[ear].Length, (int)(0.06f * SfxBuffer.Rate));
                for (int i = 0; i < fade; i++) ears[ear][ears[ear].Length - 1 - i] *= i / (float)fade;
            }
            Level(ears, mix.peak);
            WriteStereo($"{folder}/{name}.wav", ears);
        }

        /// <summary>
        /// Lifts the quiet body and echo of a shot towards its crack, as ears and films do. Without it a
        /// recorded gunshot is a loud click with nothing behind it.
        /// </summary>
        private static void Thicken(float[] s, float amount)
        {
            float loud = 0f, release = Mathf.Exp(-1f / (0.03f * SfxBuffer.Rate));
            for (int i = 0; i < s.Length; i++)
            {
                loud = Mathf.Max(Mathf.Abs(s[i]), loud * release);
                float fade = 1f - i / (float)s.Length;
                s[i] *= Mathf.Pow(Mathf.Max(loud, 0.004f), -amount) * fade;
            }
        }

        private static void Level(float[][] ears, float peak)
        {
            float max = 0.0001f;
            foreach (float[] ear in ears) foreach (float s in ear) max = Mathf.Max(max, Mathf.Abs(s));
            foreach (float[] ear in ears) for (int i = 0; i < ear.Length; i++) ear[i] *= peak / max;
        }

        /// <summary>Cuts a layer out of its recording (from its first real sound on), then changes speed and tone. Peak is 1.</summary>
        private static float[] Prepare(Layer layer, int ear)
        {
            float[][] all = Source(layer.file);
            float[] s = all[ear];
            int start = (int)(layer.from * SfxBuffer.Rate);
            float loudest = 0.0001f;
            int stop = Mathf.Min(s.Length, start + (int)(layer.length * SfxBuffer.Rate));
            for (int i = start; i < stop; i++) loudest = Mathf.Max(loudest, Mathf.Max(Mathf.Abs(all[0][i]), Mathf.Abs(all[1][i])));
            while (start < stop - 1 && Mathf.Max(Mathf.Abs(all[0][start]), Mathf.Abs(all[1][start])) < loudest * 0.06f) start++;
            start = Mathf.Max(0, start - 60);

            var o = new float[Mathf.Max(1, (int)((stop - start) / layer.pitch))];
            for (int i = 0; i < o.Length; i++)
            {
                float x = start + i * layer.pitch;
                int a = Mathf.Min((int)x, s.Length - 1), b = Mathf.Min(a + 1, s.Length - 1);
                o[i] = Mathf.Lerp(s[a], s[b], x - (int)x) / loudest;
            }
            int fade = Mathf.Min(o.Length, 900);
            for (int i = 0; i < fade; i++) o[o.Length - 1 - i] *= i / (float)fade;
            if (layer.high > 0f) Filter(o, layer.high, false);
            if (layer.low > 0f) Filter(o, layer.low, true);
            return o;
        }

        private static void Filter(float[] s, float cutoff, bool highPass)
        {
            float c = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SfxBuffer.Rate), y = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                y += (s[i] - y) * c;
                s[i] = highPass ? s[i] - y : y;
            }
        }

        /// <summary>A recording as two ears at the mixing rate.</summary>
        private static float[][] Source(string name)
        {
            if (cache.TryGetValue(name, out float[][] ears)) return ears;
            string path = new[] { ".wav", ".ogg", ".mp3" }.Select(e => $"{SourceDir}/{name}{e}").First(File.Exists);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.DecompressOnLoad || settings.compressionFormat != AudioCompressionFormat.PCM)
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad; // GetData needs it
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) throw new InvalidOperationException("Could not read " + path);
            float step = clip.frequency / (float)SfxBuffer.Rate;
            int length = (int)(clip.samples / step);
            ears = new[] { new float[length], new float[length] };
            for (int ear = 0; ear < 2; ear++)
            {
                int channel = Mathf.Min(ear, clip.channels - 1);
                for (int i = 0; i < length; i++)
                {
                    float x = i * step;
                    int a = Mathf.Min((int)x, clip.samples - 1), b = Mathf.Min(a + 1, clip.samples - 1);
                    ears[ear][i] = Mathf.Lerp(data[a * clip.channels + channel], data[b * clip.channels + channel], x - a);
                }
            }
            cache[name] = ears;
            return ears;
        }

        private static void WriteStereo(string path, float[][] ears)
        {
            using (var w = new BinaryWriter(new FileStream(path, FileMode.Create)))
            {
                int bytes = ears[0].Length * 4;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)2); w.Write(SfxBuffer.Rate); w.Write(SfxBuffer.Rate * 4); w.Write((short)4); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                for (int i = 0; i < ears[0].Length; i++)
                    for (int ear = 0; ear < 2; ear++)
                        w.Write((short)Mathf.Clamp(Mathf.RoundToInt(ears[ear][i] * 32767f), -32768, 32767));
            }
        }
    }
}
