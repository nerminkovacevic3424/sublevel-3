using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Finds the recording of a spoken line. A file is named after the voice and the words, so changing
    /// a line in the story makes its old recording useless and leaves it silent until a new one is made:
    /// "Export" lists every line that is used, and D:/VoiceTools/speak3.py records the missing ones with
    /// Chatterbox (Resemble AI, MIT licence), after speakers in CREMA-D and LibriTTS-R. Dan is recorded by
    /// D:/VoiceTools/speakdan.py instead: the acting after CREMA-D, the voice after a CC0 recording donated for voice cloning.
    /// </summary>
    public static class VoiceLines
    {
        public const string Dir = "Assets/_Project/Audio/Voice";
        private const string List = "D:/VoiceTools/lines.json";

        [System.Serializable] private class Entry { public string file, voice, text; public float mood; }
        [System.Serializable] private class Entries { public List<Entry> lines = new List<Entry>(); }

        private static readonly Dictionary<string, Entry> used = new Dictionary<string, Entry>();

        /// <summary>voice: see CAST in speak3.py: dan, tom, core (the thing using Tom's voice), krall, ilse... A text with "|" is put
        /// together from one recording per fragment. mood: 0.4 calm, 0.8 afraid, 1.2 panic.</summary>
        internal static AudioClip Clip(string voice, string text, float mood)
        {
            string words = Regex.Replace(text, "<[^>]+>", "").Replace("\n", " ").Trim();
            if (!words.Any(char.IsLetter)) return null;
            string file = voice + "_" + Hash(voice + "|" + mood.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "|" + words);
            used[file] = new Entry { file = file, voice = voice, text = words, mood = mood };
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{Dir}/{file}.wav");
        }

        private static string Hash(string s)
        {
            uint h = 2166136261;
            foreach (byte b in Encoding.UTF8.GetBytes(s)) h = (h ^ b) * 16777619;
            return h.ToString("x8");
        }

        internal static int Missing => used.Values.Count(e => !File.Exists($"{Dir}/{e.file}.wav"));

        /// <summary>For the bridge: writes the list of all lines for the recording script.</summary>
        public static void Export()
        {
            used.Clear();
            Phase21Story.AllLines();
            Phase22Builder.Barks();
            Phase25Story.AllLines();
            Phase28Scenes.AllLines();
            Phase28Places.AllLines();
            Directory.CreateDirectory(Dir);
            File.WriteAllText(List, JsonUtility.ToJson(new Entries { lines = used.Values.ToList() }, true));
            Debug.Log($"[Voices] {used.Count} lines, {Missing} not recorded yet.");
        }
    }
}
