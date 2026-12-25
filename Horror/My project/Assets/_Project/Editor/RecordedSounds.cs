using System.Collections.Generic;
using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Puts the recorded door and menu sounds (Audio/Recorded/Doors and /UI, mixed by D:/HorrorShooter/Tools/Sounds/mix.py from
    /// CC0 recordings) in place of the synthesised ones of the first phases. Runs last, over whatever the older builders made.
    /// </summary>
    public static class RecordedSounds
    {
        private const string Dir = "Assets/_Project/Audio/Recorded/";
        private const int Variants = 4;

        /// <summary>The recorded sound for a synthesised one of the same name, or null.</summary>
        internal static AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Dir}{name}.wav");

        /// <summary>Everything below these objects. Returns how many clips were changed.</summary>
        internal static int Apply(IEnumerable<GameObject> roots)
        {
            int changed = 0;
            foreach (MonoBehaviour b in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (b == null) continue;
                var so = new SerializedObject(b);
                int before = changed;
                void Put(string field, string name)
                {
                    SerializedProperty p = so.FindProperty(field);
                    AudioClip clip = Load(name);
                    if (clip == null) { Debug.LogError("[Sounds] Missing " + name); return; }
                    if (p == null || p.objectReferenceValue == clip) return;
                    p.objectReferenceValue = clip;
                    changed++;
                }

                switch (b)
                {
                    case Door door: Dress(door, so, Put); break;
                    case HidingSpot spot when spot.transform.Find("Door1") != null: // a bed has none
                        foreach (string field in new[] { "openClips", "closeClips" })
                        {
                            SerializedProperty list = so.FindProperty(field);
                            if (list.arraySize != 2) { list.arraySize = 2; changed++; }
                            for (int i = 0; i < 2; i++) Put($"{field}.Array.data[{i}]", $"Doors/Locker_{(field[0] == 'o' ? "Open" : "Close")}_{i + 1}");
                        }
                        break;
                    case MenuButtonFX _: Put("hoverClip", "UI/Hover"); Put("clickClip", "UI/Click"); break;
                    case MainMenuUI _: Put("clickClip", "UI/Click"); Put("startClip", "UI/Start"); break;
                    case MenuStack _: Put("navigateClip", "UI/Click"); break;
                    case PauseMenuUI _: Put("openClip", "UI/Open"); Put("closeClip", "UI/Back"); break;
                    case InventoryUI _: Put("openClip", "UI/Open"); Put("closeClip", "UI/Back"); break;
                }
                if (changed != before) so.ApplyModifiedPropertiesWithoutUndo();
            }
            return changed;
        }

        /// <summary>None of these licences asks for a name; they get one anyway.</summary>
        internal static void Credits(Transform hud)
        {
            Text credits = hud.GetComponentInChildren<EndingUI>(true).transform.Find("Content/CreditsViewport/Credits").GetComponent<Text>();
            const string doors = "Doors - Joseph Sardin (BigSoundBank), qubodup, Cough-E, sinny, BMacZero (CC0)";
            const string voice = "Dan - acted after CREMA-D, with a voice given to the\nUnmute Voice Donation Project by Kyutai (CC0)";
            string t = credits.text;
            if (!t.Contains(doors)) t = t.Replace("Reload sounds -", doors + "\nReload sounds -");
            if (!t.Contains(voice)) t = t.Replace("LibriTTS-R - Koizumi and others (CC BY 4.0)\n", "LibriTTS-R - Koizumi and others (CC BY 4.0)\n" + voice + "\n");
            const string cries = "Dan's cries - emopreben (CC0)";
            if (!t.Contains(cries)) t = t.Replace("Reload sounds -", cries + "\nReload sounds -");
            if (!t.Contains(doors) || !t.Contains(voice)) Debug.LogError("[Sounds] The credits have changed: names are missing.");
            credits.text = t;
        }

        private static void Dress(Door door, SerializedObject so, System.Action<string, string> put)
        {
            put("lockedClip", "Doors/Locked");
            put("unlockClip", "Doors/Unlock");
            if (so.FindProperty("motion").enumValueIndex == (int)DoorMotion.Hinged)
            {
                // Neighbours sound different, and each door always sounds like itself.
                Vector3 p = door.transform.position;
                int k = Mathf.Abs(Mathf.RoundToInt(p.x * 3f) + Mathf.RoundToInt(p.z * 5f)) % Variants;
                string end = k == 0 ? "" : "_" + (k + 1);
                put("openClip", "Doors/Hinge_Open" + end);
                put("closeClip", "Doors/Hinge_Close" + end);
                put("bashClip", "Doors/Bash");
                return;
            }
            Vector3 slide = so.FindProperty("slideOffset").vector3Value;
            float seconds = so.FindProperty("openTime").floatValue;
            string clip = door.name.Contains("MineGate") ? "BigGate" : slide.y < 1f ? "Slide" : seconds > 2f ? "Shutter" : door.name.Contains("Shutter") || door.name.Contains("Reception") ? "ShutterShort" : "Grate";
            put("openClip", "Doors/" + clip);
            put("closeClip", "Doors/" + clip);
        }
    }
}
