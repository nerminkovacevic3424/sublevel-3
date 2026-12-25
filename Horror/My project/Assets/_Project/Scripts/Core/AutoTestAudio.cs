using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Automated tests only: writes everything the player would hear to a WAV file, and once a second
    /// which sounds are playing and how loud. Sits on the AudioListener.
    /// </summary>
    internal sealed class AutoTestAudio : MonoBehaviour
    {
        private readonly List<float> samples = new List<float>(48000 * 2 * 60);
        private readonly object gate = new object();
        private readonly System.Text.StringBuilder playing = new System.Text.StringBuilder();
        private int channels = 2, rate;
        private float next;

        internal static AutoTestAudio Begin()
        {
            var tap = Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<AutoTestAudio>();
            tap.rate = AudioSettings.outputSampleRate;
            ClearSpeech.ThroughListener = true;
            foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsInactive.Include)) s.bypassListenerEffects = false;
            return tap;
        }

        private void OnAudioFilterRead(float[] data, int count)
        {
            lock (gate) { channels = count; samples.AddRange(data); }
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            float at;
            lock (gate) at = samples.Count / (float)(channels * Mathf.Max(rate, 1));
            Vector3 ear = transform.position;
            string now = string.Join("; ", FindObjectsByType<AudioSource>().Where(s => s.isPlaying && s.volume > 0.01f && (s.spatialBlend < 0.5f || Vector3.Distance(s.transform.position, ear) < s.maxDistance))
                .Select(s => $"{(s.clip != null ? s.clip.name : "shots")}@{s.name} v{s.volume:0.00} b{s.spatialBlend:0.0} d{Vector3.Distance(s.transform.position, ear):0}"));
            playing.AppendLine($"{at:0.0}\t{UI.SubtitleUI.IsBusy}\t{now}");
        }

        internal void Save(string path)
        {
            float[] all;
            lock (gate) all = samples.ToArray();
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = all.Length * 2;
                w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
                w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                w.Write("data".ToCharArray()); w.Write(bytes);
                foreach (float f in all) w.Write((short)(Mathf.Clamp(f, -1f, 1f) * 32767f));
            }
            File.WriteAllText(Path.ChangeExtension(path, ".txt"), playing.ToString());
            Destroy(this);
        }
    }
}
