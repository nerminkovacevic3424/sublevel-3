using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Events;
using UnityEditor;
using UnityEngine;
using Mix = HorrorGame.EditorTools.WeaponSounds.Mix;
using Layer = HorrorGame.EditorTools.WeaponSounds.Layer;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Monster voices, scares and radio noises mixed from real recordings (Audio/Recorded/Source/Horror,
    /// credits in Audio/Recorded/LICENSE.txt), with the mixer of WeaponSounds. A monster is two or
    /// three recordings on top of each other, slowed down: a human scream under an animal's roar.
    /// Raise Version after changing a recipe.
    /// </summary>
    public static class HorrorSounds
    {
        private const int Version = 6;
        private const string OutDir = "Assets/_Project/Audio/Recorded/Horror";
        private const string EnemyDir = "Assets/_Project/Settings/Enemies";

        private static Layer H(string file, float gain = 1f, float pitch = 1f, float at = 0f, float from = 0f, float length = 9f, float low = 0f, float high = 0f) =>
            WeaponSounds.L("Horror/" + file, at, gain, pitch, from, length, low, high);

        private static Layer W(string file, float gain = 1f, float pitch = 1f, float at = 0f, float length = 9f, float high = 0f) =>
            WeaponSounds.L(file, at, gain, pitch, 0f, length, 0f, high);

        /// <summary>drive = how torn it sounds, room = how much of the room is heard with it.</summary>
        private static Mix M(float seconds, float peak, float drive, float room, params Layer[] layers) =>
            new Mix { seconds = seconds, peak = peak, drive = drive, room = room, layers = layers };

        private static Dictionary<string, Mix> Recipes()
        {
            var r = new Dictionary<string, Mix>();
            void Set(string name, params Mix[] mixes) { for (int i = 0; i < mixes.Length; i++) r[$"{name}_{i + 1}"] = mixes[i]; }

            // ---- Crawler: blind, wet, quick. Clicks and gurgles; shrieks when it has heard you.
            Set("Crawler_Idle",
                M(1.6f, 0.5f, 1f, 0.12f, H("slime_06", 1f, 0.6f, high: 2500f)),
                M(1.8f, 0.55f, 1f, 0.12f, H("beastB_1", 0.8f, 0.85f, high: 2600f), H("slime_02", 0.4f, 0.7f, 0.3f)),
                M(1.5f, 0.5f, 1f, 0.15f, H("bug_05", 0.7f, 0.5f), H("breath_02", 0.8f, 0.8f, 0.2f)),
                M(1.9f, 0.5f, 1f, 0.12f, H("Zombie_01", 1f, 1.1f, high: 2800f), H("slime_05", 0.4f, 0.6f, 0.7f)),
                M(1.6f, 0.45f, 1f, 0.15f, H("breath", 1f, 1.1f), H("bug_08", 0.4f, 0.55f, 0.5f)),
                M(1.4f, 0.5f, 1f, 0.12f, H("beastB_11", 0.9f, 1f, high: 2400f)));
            Set("Crawler_Hunt",
                M(1.3f, 0.8f, 1.6f, 0.08f, H("beastB_1", 1f, 1.2f)),
                M(0.9f, 0.8f, 1.6f, 0.08f, H("beastB_12", 1f, 1.05f)),
                M(0.9f, 0.8f, 1.6f, 0.08f, H("beastB_9", 1f, 1.1f)),
                M(1.1f, 0.8f, 1.5f, 0.08f, H("Zombie_03", 1f, 1.2f), H("beastB_10", 0.5f, 1.1f, 0.1f)),
                M(1.5f, 0.75f, 1.4f, 0.08f, H("Zombie_04", 1f, 1.25f)));
            Set("Crawler_Alert",
                M(1.9f, 0.97f, 2.4f, 0.22f, H("scream_01", 1f, 0.85f), H("beastB_12", 0.6f, 0.9f)),
                M(1.9f, 0.97f, 2.4f, 0.22f, H("scream_02", 1f, 0.8f), H("beastB_9", 0.6f, 0.85f)),
                M(2.2f, 0.97f, 2.2f, 0.2f, H("Monster_00", 1f, 1.4f), H("Scream_Male_04", 0.5f, 1.3f)),
                M(2.0f, 0.97f, 2.2f, 0.2f, H("Monster_04", 1f, 1.45f, length: 1.6f), H("Scream_Male_03", 0.5f, 1.35f, 0.05f)));
            Set("Crawler_Attack",
                M(0.7f, 0.95f, 2f, 0.06f, H("beastB_17", 1f, 1.1f)),
                M(0.7f, 0.95f, 2f, 0.06f, H("beastA_5", 1f, 1.1f)),
                M(0.7f, 0.95f, 2f, 0.06f, H("beastB_10", 1f, 1.15f)),
                M(0.8f, 0.95f, 2f, 0.06f, H("beastA_4", 1f, 1.15f)));
            Set("Crawler_Hurt",
                M(0.6f, 0.9f, 1.6f, 0.06f, H("beastA_3", 1f, 1.2f)), M(0.7f, 0.9f, 1.6f, 0.06f, H("beastB_2", 1f, 1.25f)),
                M(0.6f, 0.9f, 1.6f, 0.06f, H("beastB_8", 1f, 1.2f)), M(0.6f, 0.9f, 1.6f, 0.06f, H("beastB_6", 1f, 1.3f)));
            Set("Crawler_Death",
                M(2.6f, 0.95f, 1.6f, 0.12f, H("Zombie_02", 1f, 1.15f), H("Bonecrack_00", 0.5f, 0.9f, 0.1f)),
                M(2.2f, 0.95f, 1.6f, 0.12f, H("Monster_01", 1f, 0.95f), H("slime_01", 0.5f, 0.7f, 0.9f)));

            // ---- Stalker: it used to be somebody. Slow breath, broken words, a human scream gone wrong.
            Set("Stalker_Idle",
                M(3.4f, 0.5f, 1f, 0.18f, H("Breath_Scared_08", 1f, 0.55f, high: 2600f)),
                M(4.2f, 0.55f, 1f, 0.16f, H("Zombie_00", 1f, 0.8f, high: 2600f)),
                M(3.3f, 0.5f, 1f, 0.18f, H("Zombie_02", 1f, 0.8f, high: 2400f)),
                M(2.4f, 0.5f, 1f, 0.18f, H("Zombie_04", 1f, 0.74f, high: 2400f)),
                M(3.6f, 0.45f, 1f, 0.2f, H("Breath_Scared_05", 1f, 0.5f, high: 2200f), H("Bonecrack_03", 0.25f, 0.8f, 1.9f)),
                M(1.8f, 0.5f, 1f, 0.18f, H("Zombie_03", 1f, 0.66f, high: 2200f)));
            Set("Stalker_Hunt",
                M(1.5f, 0.85f, 1.6f, 0.1f, H("Zombie_01", 1f, 0.75f)), M(1.7f, 0.85f, 1.6f, 0.1f, H("beastA_6", 1f, 0.75f)),
                M(1.7f, 0.85f, 1.6f, 0.1f, H("beastA_8", 1f, 0.75f)), M(1.7f, 0.85f, 1.6f, 0.1f, H("beastB_1", 1f, 0.7f)),
                M(2.1f, 0.85f, 1.5f, 0.1f, H("Zombie_04", 1f, 0.9f), H("beastB_11", 0.5f, 0.7f, 0.4f)));
            Set("Stalker_Alert",
                M(3.6f, 0.97f, 2.6f, 0.24f, H("Scream_Male_00", 1f, 0.72f), H("Monster_02", 0.7f, 0.95f)),
                M(3.2f, 0.97f, 2.6f, 0.24f, H("Scream_Male_01", 1f, 0.66f), H("Monster_06", 0.7f, 0.95f)),
                M(3.0f, 0.97f, 2.6f, 0.24f, H("Scream_Male_04", 1f, 0.6f), H("Monster_00", 0.6f, 1.05f)),
                M(3.2f, 0.97f, 2.6f, 0.24f, H("scream_02", 0.8f, 0.6f), H("Scream_Male_02", 0.9f, 0.6f, 0.1f), H("Monster_03", 0.5f, 1.05f)));
            Set("Stalker_Attack",
                M(1f, 0.95f, 2f, 0.08f, H("beastA_1", 1f, 0.85f)), M(1f, 0.95f, 2f, 0.08f, H("beastB_14", 1f, 0.85f)),
                M(1f, 0.95f, 2f, 0.08f, H("beastB_4", 1f, 0.8f)), M(0.9f, 0.95f, 2f, 0.08f, H("beastA_9", 1f, 0.85f)));
            Set("Stalker_Hurt",
                M(0.7f, 0.9f, 1.7f, 0.08f, H("beastA_2", 1f, 0.85f)), M(0.8f, 0.9f, 1.7f, 0.08f, H("beastA_7", 1f, 0.8f)),
                M(0.8f, 0.9f, 1.7f, 0.08f, H("beastB_5", 1f, 0.8f)), M(0.9f, 0.9f, 1.7f, 0.08f, H("beastB_13", 1f, 0.85f)));
            Set("Stalker_Death",
                M(3.4f, 0.95f, 1.7f, 0.16f, H("Scream_Male_03", 0.8f, 0.6f), H("Zombie_02", 0.8f, 0.8f, 0.6f)),
                M(3.6f, 0.95f, 1.7f, 0.16f, H("Monster_06", 1f, 0.8f), H("Bonecrack_02", 0.5f, 0.8f, 0.4f)));

            // ---- Brute: felt more than heard. Everything at half speed.
            System.Action<SfxBuffer> chest = b => b.Tone(0f, 1.6f, 52f, 34f, 0.08f, 0.6f, 0.5f);
            Set("Brute_Idle",
                M(5.5f, 0.6f, 1.2f, 0.18f, H("Monster_05", 1f, 0.55f, length: 2.8f, high: 1500f)),
                M(4f, 0.6f, 1.2f, 0.18f, H("snore", 1f, 0.45f, high: 1200f)),
                M(4.2f, 0.55f, 1f, 0.18f, H("Breath_Scared_00", 1f, 0.42f, high: 1300f)),
                M(3f, 0.6f, 1.2f, 0.18f, H("beastA_6", 1f, 0.42f, high: 1200f)),
                M(4.4f, 0.55f, 1.2f, 0.18f, H("snore_02", 1f, 0.5f, high: 1200f)));
            Set("Brute_Hunt",
                M(1.9f, 0.92f, 2f, 0.12f, H("beastA_1", 1f, 0.5f)), M(2.4f, 0.92f, 2f, 0.12f, H("beastA_8", 1f, 0.5f)),
                M(1.9f, 0.92f, 2f, 0.12f, H("beastA_10", 1f, 0.5f)), M(2.8f, 0.92f, 2f, 0.12f, H("Monster_01", 1f, 0.58f)));
            Set("Brute_Alert",
                M(5f, 0.98f, 3f, 0.26f, H("Monster_03", 1f, 0.62f), H("Scream_Male_00", 0.4f, 0.45f)),
                M(5f, 0.98f, 3f, 0.26f, H("Monster_02", 1f, 0.58f), H("beastA_8", 0.6f, 0.45f, 0.2f)),
                M(5f, 0.98f, 3f, 0.26f, H("Monster_00", 1f, 0.58f), H("Scream_Male_01", 0.35f, 0.42f, 0.3f)));
            Set("Brute_Attack",
                M(1.3f, 0.97f, 2.4f, 0.1f, H("beastB_4", 1f, 0.55f)), M(1.2f, 0.97f, 2.4f, 0.1f, H("beastA_9", 1f, 0.55f)), M(1.2f, 0.97f, 2.4f, 0.1f, H("beastB_15", 1f, 0.55f)));
            Set("Brute_Hurt",
                M(1f, 0.92f, 2f, 0.1f, H("beastA_7", 1f, 0.55f)), M(1f, 0.92f, 2f, 0.1f, H("beastB_5", 1f, 0.55f)), M(1f, 0.92f, 2f, 0.1f, H("beastA_2", 1f, 0.55f)));
            Set("Brute_Death", M(5.5f, 0.97f, 2.2f, 0.2f, H("Monster_04", 1f, 0.6f), H("Monster_06", 0.6f, 0.5f, 1.2f)));
            foreach (string n in r.Keys.Where(k => k.StartsWith("Brute_") && !k.Contains("Hurt") && !k.Contains("Attack")).ToArray()) r[n].extra = chest;

            // ---- Infected: a policeman's own voice, two days dead. Dry breath and groans, hardly any growl.
            Set("Infected_Idle",
                M(3f, 0.45f, 1f, 0.12f, H("Zombie_00", 1f, 1.0f, high: 3200f)), M(2.6f, 0.45f, 1f, 0.12f, H("Zombie_02", 1f, 1.05f, high: 3000f)),
                M(2.4f, 0.42f, 1f, 0.12f, H("Breath_Scared_03", 1f, 0.75f, high: 3000f)), M(2.6f, 0.42f, 1f, 0.12f, H("Breath_Scared_11", 1f, 0.7f, high: 2800f), H("Bonecrack_00", 0.2f, 0.9f, 1.2f)));
            Set("Infected_Hunt",
                M(1.4f, 0.8f, 1.3f, 0.08f, H("Zombie_01", 1f, 0.98f)), M(1.3f, 0.8f, 1.3f, 0.08f, H("Zombie_03", 1f, 0.95f)),
                M(1.6f, 0.8f, 1.3f, 0.08f, H("Zombie_04", 1f, 1.05f)), M(2f, 0.8f, 1.3f, 0.08f, H("Zombie_02", 1f, 1.2f)));
            Set("Infected_Alert",
                M(2.4f, 0.95f, 1.8f, 0.2f, H("Scream_Male_03", 1f, 0.86f), H("Zombie_04", 0.6f, 0.9f)), M(2.4f, 0.95f, 1.8f, 0.2f, H("Scream_Male_01", 1f, 0.84f), H("Zombie_01", 0.6f, 0.85f)),
                M(2.2f, 0.95f, 1.8f, 0.2f, H("Zombie_03", 1f, 0.8f), H("beastB_11", 0.5f, 0.9f)));
            Set("Infected_Attack", M(0.9f, 0.92f, 1.6f, 0.06f, H("Zombie_01", 1f, 1.25f)), M(0.8f, 0.92f, 1.6f, 0.06f, H("Zombie_03", 1f, 1.3f)), M(0.8f, 0.92f, 1.6f, 0.06f, H("beastB_14", 0.8f, 1.05f), H("Zombie_04", 0.6f, 1.3f)));
            Set("Infected_Hurt", M(0.6f, 0.9f, 1.5f, 0.06f, H("Zombie_03", 1f, 1.4f)), M(0.6f, 0.9f, 1.5f, 0.06f, H("Zombie_01", 1f, 1.45f)), M(0.7f, 0.9f, 1.5f, 0.06f, H("beastA_3", 0.8f, 0.95f)));
            Set("Infected_Death", M(2.8f, 0.92f, 1.4f, 0.12f, H("Zombie_02", 1f, 0.92f)), M(2.6f, 0.92f, 1.4f, 0.12f, H("Zombie_00", 1f, 1.1f), H("Bonecrack_03", 0.4f, 0.9f, 0.2f)));

            // ---- Soldier: the same behind a gas mask, close and boxy.
            Set("Soldier_Idle",
                M(3.2f, 0.5f, 1.2f, 0.06f, H("breath", 1f, 0.6f, low: 250f, high: 1700f)), M(3.2f, 0.5f, 1.2f, 0.06f, H("breath_02", 1f, 0.55f, low: 250f, high: 1700f)),
                M(3f, 0.5f, 1.3f, 0.06f, H("Zombie_00", 1f, 0.72f, low: 200f, high: 1500f)));
            Set("Soldier_Hunt",
                M(1.7f, 0.85f, 2.2f, 0.06f, H("beastA_6", 1f, 0.85f, low: 220f, high: 2300f)), M(1.7f, 0.85f, 2.2f, 0.06f, H("Zombie_01", 1f, 0.7f, low: 220f, high: 2300f)),
                M(1.7f, 0.85f, 2.2f, 0.06f, H("beastB_1", 1f, 0.78f, low: 220f, high: 2300f)));
            Set("Soldier_Alert",
                M(3f, 0.97f, 3.2f, 0.16f, H("Scream_Male_02", 1f, 0.68f, low: 200f, high: 2900f), H("Monster_06", 0.7f, 0.85f)), M(3f, 0.97f, 3.2f, 0.16f, H("Scream_Male_00", 1f, 0.6f, low: 200f, high: 2900f), H("Monster_03", 0.6f, 0.85f)));
            Set("Soldier_Attack", M(1f, 0.95f, 2.6f, 0.06f, H("beastA_9", 1f, 0.75f, high: 2800f)), M(1f, 0.95f, 2.6f, 0.06f, H("beastB_4", 1f, 0.72f, high: 2800f)), M(1f, 0.95f, 2.6f, 0.06f, H("beastA_1", 1f, 0.72f, high: 2800f)));
            Set("Soldier_Hurt", M(0.7f, 0.9f, 2.2f, 0.06f, H("beastA_2", 1f, 0.75f, high: 2600f)), M(0.7f, 0.9f, 2.2f, 0.06f, H("beastB_5", 1f, 0.7f, high: 2600f)));
            Set("Soldier_Death", M(3.6f, 0.95f, 2.2f, 0.12f, H("Scream_Male_04", 0.8f, 0.55f, high: 2600f), H("Zombie_02", 0.8f, 0.7f, 0.5f)));

            // ---- Howler: she cries when nobody is there. Then she sees you.
            Set("Howler_Idle",
                M(3f, 0.5f, 1f, 0.22f, H("Breath_Scared_05", 1f, 1.15f)), M(2.8f, 0.5f, 1f, 0.22f, H("Breath_Scared_14", 1f, 1.2f)), M(3f, 0.45f, 1f, 0.22f, H("Breath_Scared_17", 1f, 1.1f)),
                M(3f, 0.45f, 1f, 0.24f, H("Zombie_00", 1f, 1.5f, high: 3400f)));
            Set("Howler_Hunt",
                M(1.2f, 0.85f, 1.8f, 0.1f, H("scream_01", 1f, 1.2f)), M(1.2f, 0.85f, 1.8f, 0.1f, H("beastB_12", 1f, 1.35f)), M(1.2f, 0.85f, 1.8f, 0.1f, H("Zombie_04", 1f, 1.6f)));
            Set("Howler_Alert",
                M(3.4f, 0.99f, 2.8f, 0.34f, H("scream_02", 1f, 1.05f), H("scream_02", 0.7f, 1.5f, 0.08f), H("Scream_Male_01", 0.4f, 1.6f)),
                M(3.4f, 0.99f, 2.8f, 0.34f, H("scream_01", 1f, 1.0f), H("Scream_Male_00", 0.6f, 1.55f, 0.05f), H("scream_01", 0.7f, 1.45f, 0.4f)));
            Set("Howler_Attack", M(0.7f, 0.95f, 2f, 0.08f, H("scream_01", 1f, 1.4f)), M(0.7f, 0.95f, 2f, 0.08f, H("beastB_17", 1f, 1.4f)), M(0.7f, 0.95f, 2f, 0.08f, H("scream_02", 1f, 1.5f)));
            Set("Howler_Hurt", M(0.6f, 0.9f, 1.8f, 0.08f, H("beastB_2", 1f, 1.55f)), M(0.6f, 0.9f, 1.8f, 0.08f, H("scream_01", 0.9f, 1.6f)));
            Set("Howler_Death", M(3f, 0.95f, 1.8f, 0.24f, H("scream_02", 1f, 0.85f), H("Breath_Scared_08", 0.7f, 1f, 1f)));

            // ---- Overseer: the Core itself, breathing through a man.
            Set("Overseer_Idle", M(5.5f, 0.65f, 1.4f, 0.24f, H("Monster_05", 1f, 0.45f, high: 1300f)), M(5f, 0.6f, 1.4f, 0.24f, H("Zombie_00", 1f, 0.42f, high: 1300f)), M(5f, 0.6f, 1.4f, 0.24f, H("snore_02", 1f, 0.38f, high: 1100f)));
            Set("Overseer_Hunt", M(3f, 0.94f, 2.4f, 0.16f, H("Monster_01", 1f, 0.5f)), M(2.6f, 0.94f, 2.4f, 0.16f, H("beastA_8", 1f, 0.42f)), M(2.6f, 0.94f, 2.4f, 0.16f, H("beastA_10", 1f, 0.42f)));
            Set("Overseer_Alert", M(5.5f, 0.99f, 3.4f, 0.34f, H("Monster_02", 1f, 0.5f), H("Scream_Male_02", 0.6f, 0.42f, 0.2f), H("Monster_06", 0.6f, 0.45f, 0.6f)), M(5.5f, 0.99f, 3.4f, 0.34f, H("Monster_00", 1f, 0.5f), H("Scream_Male_03", 0.6f, 0.4f, 0.3f)));
            Set("Overseer_Attack", M(1.5f, 0.98f, 2.6f, 0.14f, H("beastB_4", 1f, 0.45f)), M(1.5f, 0.98f, 2.6f, 0.14f, H("beastB_15", 1f, 0.45f)));
            Set("Overseer_Hurt", M(1.2f, 0.94f, 2.2f, 0.14f, H("beastB_5", 1f, 0.45f)), M(1.2f, 0.94f, 2.2f, 0.14f, H("beastA_7", 1f, 0.45f)));
            Set("Overseer_Death", M(7f, 0.98f, 2.6f, 0.34f, H("Monster_04", 1f, 0.5f), H("Scream_Male_01", 0.6f, 0.4f, 1f), H("Monster_06", 0.7f, 0.42f, 2f)));
            foreach (string n in r.Keys.Where(k => k.StartsWith("Overseer_") && !k.Contains("Hurt") && !k.Contains("Attack")).ToArray()) r[n].extra = chest;

            // ---- The Warden: slow breath, and the keys
            Set("Warden_Idle", M(3.6f, 0.6f, 1.2f, 0.16f, H("Breath_Scared_00", 1f, 0.5f, high: 1700f)), M(3.8f, 0.55f, 1.2f, 0.16f, H("snore_02", 1f, 0.62f, high: 1500f)), M(3.2f, 0.55f, 1.2f, 0.16f, H("Zombie_02", 1f, 0.55f, high: 1500f)));
            Set("Warden_Hunt", M(2f, 0.9f, 2f, 0.12f, H("beastA_8", 1f, 0.6f)), M(1.9f, 0.9f, 2f, 0.12f, H("beastA_1", 1f, 0.58f)), M(2.2f, 0.9f, 2f, 0.12f, H("Monster_01", 1f, 0.7f)));
            Set("Warden_Alert", M(3.8f, 0.98f, 2.8f, 0.26f, H("Monster_02", 1f, 0.72f), H("Scream_Male_02", 0.5f, 0.55f, 0.1f)), M(3.8f, 0.98f, 2.8f, 0.26f, H("Monster_03", 1f, 0.75f), H("Scream_Male_04", 0.5f, 0.55f, 0.1f)));
            Set("Warden_Attack", M(1.1f, 0.96f, 2.2f, 0.08f, H("beastB_4", 1f, 0.65f)), M(1.1f, 0.96f, 2.2f, 0.08f, H("beastA_9", 1f, 0.65f)));
            Set("Warden_Hurt", M(0.9f, 0.9f, 1.8f, 0.08f, H("beastB_5", 1f, 0.62f)), M(0.9f, 0.9f, 1.8f, 0.08f, H("beastA_7", 1f, 0.62f)));
            Set("Warden_Death", M(2f, 0.9f, 1.8f, 0.1f, H("Monster_04", 1f, 0.7f)));
            Set("Keys", Jingle(1f, 1), Jingle(0.94f, 2), Jingle(1.06f, 3), Jingle(0.98f, 4));

            // ---- The Ward and the old drift
            Set("Scrape", With(M(0.8f, 0.45f, 1f, 0.03f, H("slime_02", 0.02f, 0.7f)), b => { b.Noise(0f, 0.7f, 0.12f, 0.25f, 0.5f, 180f, 1500f); b.LowPass(1700f); }),
                With(M(0.9f, 0.45f, 1f, 0.03f, H("slime_05", 0.02f, 0.6f)), b => { b.Noise(0f, 0.8f, 0.2f, 0.3f, 0.5f, 140f, 1200f); b.LowPass(1500f); }));
            r["Lift_Crash"] = With(M(5f, 0.99f, 3f, 0.3f, H("Hit_Very_Bassy_1", 1f, 0.8f, 0.9f), W("metal_slam_01", 1f, 0.45f, 1f, 2f), W("metal_hit_03", 0.7f, 0.5f, 1.3f, 1f), W("metal_falling_01", 0.8f, 0.7f, 1.6f, 3f), H("Gate_Open_00", 0.9f, 1.3f)), boomAt(1f));
            r["Blast"] = With(M(5f, 0.99f, 3f, 0.34f, H("Hit_Very_Bassy_3", 1f, 0.7f), H("Hit_Bassy_5", 0.8f, 0.6f)), b => { b.Tone(0f, 2.4f, 62f, 24f, 0.002f, 0.8f, 1.2f); b.Noise(0f, 1.6f, 0.002f, 0.4f, 1f, 40f, 2600f); for (int i = 0; i < 9; i++) b.Noise(0.7f + i * 0.27f, 0.2f, 0.003f, 0.05f, 0.35f - i * 0.03f, 120f, 1500f); });
            r["Reactor"] = With(M(7f, 0.98f, 2.4f, 0.4f, H("Hit_Very_Bassy_2", 1f, 0.6f), H("Hit_Very_Bassy_3", 0.8f, 0.5f, 0.4f)), b => { b.Tone(0f, 5f, 48f, 20f, 0.3f, 2f, 1.2f); b.Noise(0f, 4f, 0.05f, 1.2f, 0.7f, 30f, 700f); });
            r["Fuse"] = With(M(6f, 0.4f, 1f, 0.05f, H("breath", 0.01f, 1f)), b => { b.Noise(0f, 6f, 0.05f, 6f, 0.3f, 1800f, 5200f); for (int i = 0; i < 40; i++) b.Click(0.1f + i * 0.145f, 2600f + (i * 37 % 9) * 160f, 0.25f); });
            r["Goggles_On"] = With(M(1.3f, 0.45f, 1f, 0f, W("metal_hit_05", 0.05f, 2f, 0f, 0.05f)), b => { b.Click(0.01f, 1700f, 0.6f); b.Tone(0.06f, 1.1f, 700f, 5200f, 0.3f, 0.5f, 0.12f); });
            r["Goggles_Off"] = With(M(0.5f, 0.4f, 1f, 0f, W("metal_hit_05", 0.05f, 2f, 0f, 0.05f)), b => { b.Click(0.01f, 1300f, 0.6f); b.Tone(0.03f, 0.35f, 3600f, 500f, 0.004f, 0.2f, 0.1f); });
            r["ShaftBell"] = With(M(2.4f, 0.8f, 1f, 0.3f, W("metal_hit_01", 0.3f, 1.4f)), b => { b.Tone(0f, 2f, 880f, 878f, 0.002f, 0.7f, 0.6f); b.Tone(0f, 1.6f, 2210f, 2205f, 0.002f, 0.4f, 0.3f); });
            Set("Wheels", With(M(2.6f, 0.6f, 1f, 0.14f, W("metal_hit_05", 0.05f, 0.8f, 0f, 0.2f)), b => { for (int i = 0; i < 6; i++) b.Tone(0.1f + i * 0.4f, 0.32f, 900f + 60f * (i % 3), 1150f + 50f * (i % 2), 0.08f, 0.12f, 0.18f); b.Noise(0f, 2.4f, 0.2f, 0.8f, 0.2f, 90f, 500f); }));
            Set("RunBy", M(1.5f, 0.85f, 1.3f, 0.16f, W("wood_hit_02", 0.7f, 0.7f), W("wood_hit_02", 0.8f, 0.66f, 0.24f), W("wood_hit_02", 0.9f, 0.7f, 0.47f), W("wood_hit_02", 0.7f, 0.66f, 0.7f), H("Breath_Scared_09", 0.7f, 0.8f)));

            // ---- Dan, without words: real recordings of a frightened man
            Set("Dan_Pant", M(2.6f, 0.7f, 1f, 0f, H("Breath_Scared_02")), M(2.6f, 0.7f, 1f, 0f, H("Breath_Scared_06")), M(2.6f, 0.7f, 1f, 0f, H("Breath_Scared_10")), M(2.6f, 0.7f, 1f, 0f, H("Breath_Scared_13")));

            // ---- The forest
            r["Forest_Wind"] = With(M(16f, 0.5f, 1f, 0f, H("breath", 0.01f, 0.3f)), b =>
            {
                // Low only: anything above a few hundred hertz in a long noise is heard as static.
                b.Noise(0f, 16f, 3f, 90f, 0.5f, 45f, 210f);
                b.Noise(3f, 9f, 3.5f, 3f, 0.3f, 90f, 340f);
                b.Noise(10f, 6f, 2.5f, 2f, 0.25f, 80f, 300f);
                for (int i = 0; i < 4; i++) b.LowPass(300f); // one pass is far too gentle
            });
            r["Night_1"] = M(8.5f, 0.5f, 1f, 0.3f, H("Owl_1763", 1f));
            r["Night_2"] = M(4f, 0.45f, 1f, 0.35f, H("Owl_3459", 1f, 0.92f));
            r["Night_3"] = M(2.5f, 0.45f, 1f, 0.35f, H("Owl_3460", 1f, 0.9f));
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                r["Twig_" + (i + 1)] = With(M(1f, 0.6f, 1f, 0.12f, W("wood_breaking_01", 0.5f, 1.5f + 0.2f * k, 0f, 0.35f)), b => { b.Click(0.02f, 1900f + 300f * k, 0.6f); b.Noise(0.05f, 0.4f, 0.01f, 0.12f, 0.2f, 1500f, 7000f); });
                r["Dirt_" + (i + 1)] = With(M(0.45f, 0.6f, 1f, 0f, H("breath", 0.01f, high: 400f)), b =>
                {
                    b.Noise(0f, 0.12f, 0.006f, 0.035f, 0.8f, 70f, 420f); // the heel
                    for (int c = 0; c < 9; c++) b.Noise(0.02f + 0.018f * c + 0.004f * ((c * 7 + k * 3) % 5), 0.05f, 0.002f, 0.012f, 0.16f + 0.05f * ((c + k) % 3), 1200f + 260f * ((c * 5 + k) % 6), 7500f); // leaves
                    b.Noise(0.14f, 0.2f, 0.02f, 0.07f, 0.12f, 500f, 2200f);
                    for (int c = 0; c < 3; c++) b.LowPass(1500f); // damp earth: with bright leaves every step was a burst of static
                });
            }

            // ---- Far away in the building
            Set("Far",
                M(4.5f, 0.8f, 1f, 0.5f, H("Scream_Male_01", 1f, 0.92f, high: 900f)),
                M(4.5f, 0.8f, 1f, 0.5f, H("Scream_Male_03", 1f, 0.8f, high: 800f), W("metal_slam_01", 0.5f, 0.5f, 1.3f, 1f, 700f)),
                M(5.5f, 0.8f, 1f, 0.5f, H("Monster_03", 1f, 0.5f, high: 500f)),
                M(4f, 0.8f, 1f, 0.5f, H("Gate_Open_00", 1f, 0.45f, high: 900f)),
                M(4f, 0.8f, 1f, 0.5f, W("metal_slam_01", 1f, 0.42f, 0f, 2f, 800f), W("metal_hit_03", 0.5f, 0.5f, 0.9f, 1f, 800f)),
                M(4.5f, 0.75f, 1f, 0.5f, W("metal_hit_01", 0.6f, 0.6f, 0f, 1f, 900f), W("metal_hit_01", 0.7f, 0.6f, 0.75f, 1f, 900f), W("metal_hit_01", 1f, 0.58f, 1.5f, 1f, 900f)),
                M(6f, 0.75f, 1f, 0.5f, H("Zombie_00", 1f, 0.6f, high: 700f)),
                M(4f, 0.75f, 1f, 0.5f, W("wood_hit_02", 1f, 0.5f, 0f, 1f, 700f), H("Scream_Male_02", 0.4f, 0.9f, 0.5f, high: 600f)));

            // ---- Scares
            System.Action<SfxBuffer> boom = b => { b.Tone(0f, 1.8f, 68f, 28f, 0.002f, 0.55f, 1.1f); b.Noise(0f, 0.25f, 0.001f, 0.06f, 0.7f, 60f, 3500f); };
            Set("Sting",
                With(M(3.6f, 0.98f, 3f, 0.25f, H("Hit_High_1", 0.7f), H("scream_02", 0.8f, 0.7f), H("Scream_Male_04", 0.7f, 1.2f)), boom),
                With(M(4f, 0.98f, 2.6f, 0.25f, H("Hit_Very_Bassy_3", 1f, 1.2f), W("metal_slam_01", 1f, 0.7f)), boom),
                With(M(4f, 0.98f, 2.8f, 0.25f, H("Hit_High_18", 0.9f, 1.2f), H("Monster_02", 0.7f, 1.25f, length: 1.4f)), boom),
                With(M(4.5f, 0.98f, 2.8f, 0.3f, H("Hit_Bassy_5", 1f), H("Scream_Male_02", 0.9f, 1.3f), H("Scream_Male_02", 0.7f, 0.7f, 0.05f)), boom),
                With(M(4f, 0.98f, 2.4f, 0.25f, H("Hit_High_17", 1f, 1.3f), H("Hit_Very_Bassy_1", 0.8f, 1.3f)), boom));
            Set("Shriek",
                With(M(2.6f, 0.99f, 3.2f, 0.2f, H("Scream_Male_00", 1f, 0.95f), H("scream_01", 0.8f, 0.8f), H("Monster_02", 0.8f, 1.1f)), boom),
                With(M(2.6f, 0.99f, 3.2f, 0.2f, H("scream_02", 1f, 0.72f), H("Scream_Male_01", 1f, 1.1f), H("Monster_00", 0.7f, 1.3f, 0f, 0.4f)), boom));
            Set("BreathBehind",
                M(2.6f, 0.6f, 1f, 0.03f, H("Breath_Scared_09", 1f, 0.6f)), M(3f, 0.6f, 1f, 0.03f, H("Breath_Scared_08", 1f, 0.62f)),
                M(2.6f, 0.55f, 1f, 0.03f, H("Zombie_03", 1f, 0.62f, high: 3000f)));
            Set("Rattle", Rattle(0.9f, 1), Rattle(1.05f, 2));
            Set("Knocks", M(2.2f, 0.9f, 1.4f, 0.2f, W("wood_hit_02", 1f, 0.6f), W("wood_hit_02", 0.9f, 0.62f, 0.42f), W("wood_hit_02", 1f, 0.58f, 0.84f)),
                M(2.6f, 0.95f, 1.6f, 0.2f, W("metal_slam_01", 1f, 0.8f, 0f, 0.8f), W("metal_slam_01", 1f, 0.76f, 0.7f, 0.8f)));
            Set("BodyFall", M(1.6f, 0.95f, 1.6f, 0.12f, W("wood_hit_02", 1f, 0.42f), H("Bonecrack_01", 0.5f, 0.8f, 0.03f), W("wood_hit_02", 0.5f, 0.5f, 0.28f)));
            Set("Grab", With(M(1.8f, 0.98f, 2.6f, 0.08f, H("Monster_02", 1f, 1.1f, length: 1.3f), H("Scream_Male_03", 0.8f, 1.05f, 0.05f), W("metal_slam_01", 0.8f, 0.9f, 0f, 0.7f)), boom),
                With(M(1.8f, 0.98f, 2.6f, 0.08f, H("beastA_8", 1f, 0.8f), H("Scream_Male_04", 0.8f, 1f, 0.05f), W("metal_slam_01", 0.8f, 0.8f, 0f, 0.7f)), boom));

            // ---- Lockers
            Set("LockerOpen", M(1f, 0.5f, 1f, 0.06f, W("lock_open_01", 0.8f, 0.8f), H("Gate_Open_00", 0.5f, 1.6f, 0.05f)), M(1f, 0.5f, 1f, 0.06f, W("metal_hit_05", 0.4f, 0.8f, 0f, 0.4f), H("Gate_Open_00", 0.6f, 1.45f, 0.05f)));
            Set("LockerClose", M(0.8f, 0.5f, 1f, 0.06f, W("metal_slam_01", 1f, 1.3f, 0f, 0.5f, 2200f)), M(0.8f, 0.45f, 1f, 0.06f, W("metal_slam_01", 1f, 1.15f, 0f, 0.5f, 1800f)));

            // ---- Radio and the stuck cage
            r["Radio_On"] = With(M(0.45f, 0.4f, 1f, 0f, W("metal_hit_05", 0.05f, 2f, 0f, 0.05f)), b => { b.Click(0.01f, 2400f, 0.7f); b.Tone(0.05f, 0.09f, 1250f, 1250f, 0.004f, 0.05f, 0.25f); });
            r["Radio_Off"] = With(M(0.4f, 0.4f, 1f, 0f, W("metal_hit_05", 0.05f, 2f, 0f, 0.05f)), b => { b.Tone(0f, 0.07f, 950f, 950f, 0.004f, 0.04f, 0.22f); b.Click(0.12f, 1700f, 0.7f); });
            r["Radio_Wrong"] = With(M(2.6f, 0.5f, 2f, 0.05f, H("Zombie_00", 0.8f, 0.7f, low: 500f, high: 2200f)), b => b.Click(0.01f, 1200f, 0.6f));
            // The cage stops dead; then something lands on its roof and walks two steps.
            r["Lift_Stuck"] = With(M(4.6f, 0.95f, 2.2f, 0.25f, W("metal_slam_01", 1f, 0.55f), H("Gate_Open_00", 0.8f, 0.6f, 0.15f), W("metal_slam_01", 0.6f, 0.45f, 1.7f, 1f, 1400f), W("metal_hit_03", 0.35f, 0.5f, 2.5f, 1f, 1200f), W("metal_hit_03", 0.4f, 0.46f, 3.1f, 1f, 1200f)),
                b => b.Tone(0f, 1.4f, 62f, 28f, 0.002f, 0.5f, 1f));

            // ---- Phase 28. A pipe that is turned a quarter: a ratchet, and heavy iron falling into place. Recorded metal, no squeal.
            Set("PipeTurn",
                M(0.42f, 0.42f, 1.1f, 0.05f, W("lock_open_01", 0.5f, 0.75f, 0f, 0.14f, 3000f), W("metal_close_01", 0.9f, 0.62f, 0.09f, 0.3f, 1700f)),
                M(0.42f, 0.42f, 1.1f, 0.05f, W("lock_open_01", 0.5f, 0.68f, 0f, 0.15f, 3000f), W("metal_close_01", 0.9f, 0.56f, 0.1f, 0.3f, 1500f)),
                M(0.42f, 0.42f, 1.1f, 0.05f, W("lock_open_01", 0.45f, 0.82f, 0f, 0.12f, 3000f), W("metal_open_01", 0.8f, 0.6f, 0.08f, 0.3f, 1600f)),
                M(0.42f, 0.42f, 1.1f, 0.05f, W("lock_open_01", 0.5f, 0.72f, 0f, 0.14f, 2800f), W("metal_close_01", 0.8f, 0.68f, 0.08f, 0.3f, 1800f)));
            // A tape recorder of 1987.
            r["TapeHiss"] = With(M(40f, 0.16f, 1f, 0f, H("breath", 0.001f, high: 300f)), b =>
            {
                b.Noise(0f, 40f, 0.5f, 100f, 0.5f, 900f, 6500f);
                b.Noise(0f, 40f, 0.5f, 100f, 0.25f, 60f, 260f);
                for (int i = 0; i < 30; i++) b.Click(0.7f + i * 1.31f, 700f + 60f * (i % 5), 0.12f);
            });
            r["TapeSpool"] = With(M(3.2f, 0.35f, 1.4f, 0f, H("breath", 0.001f, high: 300f)), b =>
            {
                b.Tone(0f, 3f, 420f, 1900f, 0.3f, 6f, 0.1f);
                b.Noise(0f, 3.1f, 0.2f, 6f, 0.5f, 900f, 5000f);
                for (int i = 0; i < 90; i++) b.Click(0.05f + i * 0.033f, 900f + 11f * i, 0.16f);
                b.Click(3.12f, 500f, 1f);
            });
            r["Radio_Static"] = With(M(1.5f, 0.22f, 1f, 0f, H("breath", 0.001f, high: 300f)), b => { b.Noise(0f, 1.4f, 0.02f, 0.9f, 0.5f, 700f, 3200f); b.Click(0.02f, 1500f, 0.6f); b.Click(0.5f, 1200f, 0.4f); });
            r["Drill_Far"] = With(M(16f, 0.4f, 1.6f, 0.5f, W("metal_hit_03", 0.1f, 0.4f, 0f, 1f, 500f)), b =>
            {
                for (int i = 0; i < 130; i++) b.Noise(i * 0.12f, 0.1f, 0.004f, 0.04f, 0.5f + 0.2f * (i % 3), 60f, 420f);
                b.Tone(0f, 16f, 71f, 69f, 0.5f, 60f, 0.25f);
            });
            // The telephone in the security office: two bells, twice.
            r["Phone_Ring"] = With(M(3.4f, 0.55f, 1.1f, 0.12f, W("metal_hit_05", 0.02f, 3f, 0f, 0.05f)), b =>
            {
                foreach (float start in new[] { 0f, 0.75f, 2.2f })
                    for (int i = 0; i < 12; i++)
                    {
                        float t = start + i * 0.042f, f = i % 2 == 0 ? 1180f : 1410f;
                        b.Tone(t, 0.6f, f, f * 0.999f, 0.001f, 0.14f, 0.2f);
                        b.Tone(t, 0.4f, f * 2.72f, f * 2.71f, 0.001f, 0.06f, 0.1f);
                    }
            });
            r["Phone_Lift"] = With(M(0.9f, 0.5f, 1f, 0.05f, W("lock_open_01", 0.5f, 1.2f, 0f, 0.15f)), b => { b.Click(0.02f, 900f, 0.8f); b.Click(0.16f, 620f, 0.5f); b.Tone(0.35f, 0.5f, 425f, 425f, 0.02f, 3f, 0.05f); });
            r["Crawler_Tap"] = With(M(3.6f, 0.4f, 1f, 0.12f, H("breath_02", 0.35f, 0.7f, 1.4f)), b => { foreach (float t in new[] { 0f, 0.16f, 0.32f, 1.1f, 1.26f, 1.42f, 2.3f, 2.46f, 2.62f }) { b.Click(t, 1300f, 0.7f); b.Noise(t, 0.05f, 0.001f, 0.012f, 0.4f, 300f, 2400f); } });
            r["CellDoor"] = M(2.4f, 0.8f, 1.6f, 0.3f, H("Gate_Open_00", 0.5f, 0.8f, 0f), W("metal_slam_01", 1f, 0.7f, 0.9f, 0.9f), W("lock_open_01", 0.5f, 0.6f, 1.5f));
            // The override: a hand on cold steel; the hum of the current; the bolts.
            r["Plate"] = With(M(2.6f, 0.6f, 1.2f, 0.12f, W("metal_hit_03", 0.35f, 0.7f, 0f, 0.4f, 1200f)), b => { b.Tone(0.2f, 2.4f, 48f, 96f, 0.8f, 9f, 0.6f); b.Tone(0.2f, 2.4f, 96.7f, 193f, 1f, 9f, 0.25f); });
            r["PlateOpen"] = With(M(2.8f, 0.9f, 1.8f, 0.3f, W("metal_slam_01", 1f, 0.55f, 0f, 1f, 1800f), W("metal_open_01", 0.8f, 0.5f, 0.35f, 1f, 1500f), W("metal_slam_01", 0.8f, 0.45f, 0.9f, 1.2f, 1100f)), b => b.Tone(0f, 1.2f, 62f, 30f, 0.002f, 0.4f, 0.8f));
            r["Pen"] = With(M(4.2f, 0.3f, 1f, 0.02f, H("breath", 0.001f, high: 300f)), b =>
            {
                var random = new System.Random(3);
                for (float t = 0.1f; t < 4f; t += 0.09f + 0.14f * (float)random.NextDouble()) b.Noise(t, 0.09f, 0.012f, 0.05f, 0.35f + 0.4f * (float)random.NextDouble(), 2200f, 7000f);
            });
            r["KeyOut"] = M(2.6f, 0.75f, 1.2f, 0.06f, H("Bonecrack_02", 0.8f, 0.7f), H("slime_01", 1f, 0.55f, 0.3f), H("Bonecrack_01", 0.6f, 0.75f, 0.9f), W("metal_hit_05", 0.5f, 1.6f, 1.7f, 0.5f));
            r["CoreWake"] = With(M(5f, 0.95f, 2f, 0.4f, H("Monster_03", 1f, 0.36f, high: 700f), H("Scream_Male_01", 0.25f, 0.4f, 0.8f, high: 600f), H("burble_01", 0.5f, 0.4f, high: 900f)), b => b.Tone(0f, 4.6f, 38f, 52f, 1f, 9f, 0.8f));
            r["CoreBeat"] = With(M(1.6f, 0.8f, 1.2f, 0.2f, H("slime_02", 0.25f, 0.4f, 0.03f, high: 500f)), b => { b.Tone(0f, 0.5f, 62f, 34f, 0.004f, 0.13f, 1f); b.Tone(0.62f, 0.45f, 54f, 31f, 0.004f, 0.11f, 0.6f); });
            r["Ladder"] = M(5f, 0.6f, 1.2f, 0.25f, Enumerable.Range(0, 7).Select(i => W(i % 2 == 0 ? "metal_hit_01" : "metal_hit_03", 0.7f, 0.62f + 0.03f * (i % 3), 0.1f + i * 0.66f, 0.5f, 1500f)).ToArray());
            r["Shot"] = M(2.8f, 0.98f, 1.6f, 0.35f, W("Smg_Close_2", 1f, 0.86f), W("Smg_Far_1", 0.8f, 0.8f, 0.02f), W("Shotgun_Far_1", 0.4f, 0.9f, 0.03f));
            return r;
        }

        private static Mix With(Mix mix, System.Action<SfxBuffer> extra) { mix.extra = extra; return mix; }

        private static System.Action<SfxBuffer> boomAt(float t) => b => { b.Tone(t, 1.8f, 68f, 26f, 0.002f, 0.6f, 1.2f); b.Noise(t, 0.5f, 0.001f, 0.12f, 0.9f, 50f, 3500f); };

        /// <summary>One step of a big bunch of keys.</summary>
        private static Mix Jingle(float pitch, int seed)
        {
            var random = new System.Random(seed);
            return With(M(0.55f, 0.5f, 1f, 0.05f, W("metal_hit_05", 0.12f, 2.4f * pitch, 0.02f, 0.12f)), b =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float f = (2600f + 3400f * (float)random.NextDouble()) * pitch;
                    b.Tone(0.01f + 0.26f * (float)random.NextDouble(), 0.14f, f, f * 0.995f, 0.001f, 0.04f, 0.1f + 0.14f * (float)random.NextDouble());
                }
            });
        }

        /// <summary>Somebody shaking a locker from the inside.</summary>
        private static Mix Rattle(float pitch, int seed)
        {
            var random = new System.Random(seed);
            var layers = new List<Layer>();
            for (float t = 0f; t < 1.5f; t += 0.07f + 0.08f * (float)random.NextDouble())
                layers.Add(W(random.Next(3) == 0 ? "metal_slam_01" : "metal_hit_03", 0.5f + 0.5f * (float)random.NextDouble(), pitch * (0.85f + 0.3f * (float)random.NextDouble()), t, 0.3f, 3500f));
            return M(2f, 0.95f, 1.8f, 0.12f, layers.ToArray());
        }

        // ============================================================================ using them

        public static void Render()
        {
            string stamp = OutDir + "/.version";
            Dictionary<string, Mix> recipes = Recipes();
            bool stale = !File.Exists(stamp) || File.ReadAllText(stamp) != Version.ToString();
            if (!stale && recipes.Keys.All(n => File.Exists($"{OutDir}/{n}.wav"))) return;
            Directory.CreateDirectory(OutDir);
            WeaponSounds.cache.Clear();
            foreach (KeyValuePair<string, Mix> recipe in recipes) WeaponSounds.Render(recipe.Key, recipe.Value, OutDir);
            WeaponSounds.cache.Clear();
            File.WriteAllText(stamp, Version.ToString());
            AssetDatabase.Refresh();
            foreach (string name in recipes.Keys) // voices come from a point: one channel is enough
            {
                if (name.StartsWith("Sting") || name.StartsWith("Lift_Stuck") || name.StartsWith("Shriek")) continue;
                var importer = (AudioImporter)AssetImporter.GetAtPath($"{OutDir}/{name}.wav");
                if (importer.forceToMono) continue;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
        }

        internal static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OutDir}/{name}.wav");
            if (clip == null) Debug.LogError("[Horror sounds] Missing " + name);
            return clip;
        }

        internal static AudioClip[] Clips(string name) => Enumerable.Range(1, 12).Select(i => $"{OutDir}/{name}_{i}.wav").Where(File.Exists)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

        /// <summary>Hands the voices to the monsters, and calms the music and the distant noises down.</summary>
        internal static void Apply()
        {
            Render();
            Voice("Crawler", new Vector2(18f, 40f), new Vector2(3f, 6.5f), 11f);
            Voice("Stalker", new Vector2(20f, 45f), new Vector2(4f, 8f), 13f);
            Voice("Brute", new Vector2(16f, 36f), new Vector2(3.5f, 7f), 16f);
            Voice("Infected", new Vector2(14f, 32f), new Vector2(3f, 6f), 13f);
            Voice("Soldier", new Vector2(16f, 36f), new Vector2(3.5f, 7f), 13f);
            Voice("Warden", new Vector2(9f, 18f), new Vector2(3f, 6f), 18f);
            Voice("Howler", new Vector2(9f, 20f), new Vector2(3f, 6f), 18f);
            Voice("Overseer", new Vector2(14f, 30f), new Vector2(4f, 8f), 20f);
            foreach (DistantSounds d in Object.FindObjectsByType<DistantSounds>(FindObjectsInactive.Include))
            {
                var clips = Clips("Far").Concat(new[] { SoundBuilder.Load("Distant/MetalGroan"), SoundBuilder.Load("Distant/Steps"), SoundBuilder.Load("Distant/Drag"), SoundBuilder.Load("Distant/Whisper") });
                Phase6GameLoopBuilder.SetArray(d, "clips", clips.Cast<Object>().ToArray());
                Phase6GameLoopBuilder.Set(d, ("interval", new Vector2(45f, 110f)), ("volume", new Vector2(0.3f, 0.65f)));
            }
            foreach (MusicDirector m in Object.FindObjectsByType<MusicDirector>(FindObjectsInactive.Include))
            {
                Phase6GameLoopBuilder.Set(m, ("nearRadius", 12f), ("nearFullRadius", 3f), ("calmVolume", 0.3f), ("stingerCooldown", 45f));
                Phase6GameLoopBuilder.SetArray(m, "stingers", Clips("Sting").Cast<Object>().ToArray());
            }
            foreach (AmbientAudioZone z in Object.FindObjectsByType<AmbientAudioZone>(FindObjectsInactive.Include))
                Phase6GameLoopBuilder.Set(z, ("oneShotInterval", new Vector2(25f, 60f)), ("oneShotVolume", 0.45f));
        }

        private static void Voice(string monster, Vector2 idle, Vector2 hunt, float hear)
        {
            var d = AssetDatabase.LoadAssetAtPath<EnemyData>($"{EnemyDir}/{monster}.asset");
            d.idleClips = Clips(monster + "_Idle"); d.huntClips = Clips(monster + "_Hunt"); d.alertClips = Clips(monster + "_Alert");
            d.attackClips = Clips(monster + "_Attack"); d.hurtClips = Clips(monster + "_Hurt"); d.deathClips = Clips(monster + "_Death");
            d.idleSoundInterval = idle; d.huntSoundInterval = hunt; d.idleHearDistance = hear;
            EditorUtility.SetDirty(d);
        }

        public static void ApplyNow() => Render();
    }
}
