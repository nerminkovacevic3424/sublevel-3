using System.IO;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// A tiny offline synthesizer for placeholder sound effects (editor only).
    /// Build a sound by layering filtered noise bursts, pitched tones, metallic rings and
    /// swept band-passed noise into a buffer, then normalise it and write a 16-bit WAV.
    /// Each method returns the buffer, so calls can be chained.
    /// </summary>
    public sealed class SfxBuffer
    {
        public const int Rate = 44100;

        public readonly float[] Data;
        private readonly System.Random rng;

        public SfxBuffer(float seconds, int seed)
        {
            Data = new float[Mathf.CeilToInt(seconds * Rate)];
            rng = new System.Random(seed);
        }

        public float Rand(float min, float max) => min + (float)rng.NextDouble() * (max - min);
        private float White() => (float)rng.NextDouble() * 2f - 1f;

        /// <summary>
        /// Noise burst limited to a frequency band (lowCut..highCut Hz).
        /// attack = fade-in seconds, decay = exponential time constant in seconds.
        /// </summary>
        public SfxBuffer Noise(float start, float length, float attack, float decay, float amp, float lowCut, float highCut)
        {
            int first = Index(start);
            int count = Index(length);
            float cLow = Coef(lowCut), cHigh = Coef(highCut);
            float lpHigh = 0f, lpLow = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                lpHigh += (White() - lpHigh) * cHigh;   // remove above highCut
                lpLow += (lpHigh - lpLow) * cLow;       // the part below lowCut...
                float band = lpHigh - lpLow;            // ...is subtracted
                Add(first + i, band * Envelope(t, attack, decay, length) * amp * 2f);
            }
            return this;
        }

        /// <summary>A sine gliding exponentially from f0 to f1 Hz.</summary>
        public SfxBuffer Tone(float start, float length, float f0, float f1, float attack, float decay, float amp)
        {
            int first = Index(start);
            int count = Index(length);
            float phase = 0f;
            float ratio = f1 / Mathf.Max(f0, 1f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float f = f0 * Mathf.Pow(ratio, t / Mathf.Max(length, 0.001f));
                phase += 2f * Mathf.PI * f / Rate;
                Add(first + i, Mathf.Sin(phase) * Envelope(t, attack, decay, length) * amp);
            }
            return this;
        }

        /// <summary>Inharmonic partials: struck metal. Higher partials die faster.</summary>
        public SfxBuffer Ring(float start, float length, float[] frequencies, float decay, float amp)
        {
            for (int k = 0; k < frequencies.Length; k++)
            {
                float f = frequencies[k];
                Tone(start, length, f, f * 0.997f, 0.0005f, decay / (1f + k * 0.4f), amp / Mathf.Sqrt(k + 1f));
            }
            return this;
        }

        /// <summary>Band-passed noise whose centre frequency sweeps c0 → c1, with a soft swell (whooshes, breaths, squelches).</summary>
        public SfxBuffer Sweep(float start, float length, float c0, float c1, float q, float amp)
        {
            int first = Index(start);
            int count = Index(length);
            float damping = 1f / Mathf.Max(q, 0.1f);
            float low = 0f, band = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)Mathf.Max(count, 1);
                float centre = c0 * Mathf.Pow(c1 / Mathf.Max(c0, 1f), u);
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(centre, Rate * 0.2f) / Rate);
                low += f * band;                       // state-variable filter
                float high = White() - low - damping * band;
                band += f * high;
                float swell = Mathf.Sin(Mathf.PI * u);
                Add(first + i, band * swell * swell * amp);
            }
            return this;
        }

        /// <summary>A short, sharp mechanical click.</summary>
        public SfxBuffer Click(float start, float frequency, float amp)
        {
            Tone(start, 0.025f, frequency, frequency * 0.8f, 0.0002f, 0.003f, amp);
            return Noise(start, 0.02f, 0.0002f, 0.002f, amp * 0.5f, 1500f, 12000f);
        }

        /// <summary>Little rising "plip" tones (water).</summary>
        public SfxBuffer Bubbles(float start, float spread, int count, float amp)
        {
            for (int i = 0; i < count; i++)
            {
                float f = Rand(450f, 1100f);
                Tone(start + Rand(0f, spread), 0.04f, f, f * 1.7f, 0.001f, 0.012f, amp * Rand(0.5f, 1f));
            }
            return this;
        }

        /// <summary>Adds any function of time (seconds) to the whole buffer.</summary>
        public SfxBuffer Custom(System.Func<float, System.Func<float>, float> sample)
        {
            for (int i = 0; i < Data.Length; i++) Data[i] += sample(i / (float)Rate, White);
            return this;
        }

        /// <summary>
        /// A dark hall reverb (Freeverb-style: 8 damped combs into 4 allpasses).
        /// size 0..1 = decay length, damp 0..1 = how quickly highs die, wet 0..1 = mix.
        /// </summary>
        public SfxBuffer Reverb(float size, float damp, float wet)
        {
            int[] combs = { 1557, 1617, 1491, 1422, 1277, 1356, 1188, 1116 };
            int[] allpasses = { 556, 441, 341, 225 };
            float feedback = 0.7f + 0.28f * Mathf.Clamp01(size);
            var combBuf = new float[combs.Length][];
            var combIdx = new int[combs.Length];
            var combLp = new float[combs.Length];
            for (int c = 0; c < combs.Length; c++) combBuf[c] = new float[combs[c]];
            var apBuf = new float[allpasses.Length][];
            var apIdx = new int[allpasses.Length];
            for (int a = 0; a < allpasses.Length; a++) apBuf[a] = new float[allpasses[a]];
            for (int i = 0; i < Data.Length; i++)
            {
                float input = Data[i] * 0.015f;
                float output = 0f;
                for (int c = 0; c < combs.Length; c++)
                {
                    float y = combBuf[c][combIdx[c]];
                    output += y;
                    combLp[c] = y * (1f - damp) + combLp[c] * damp;
                    combBuf[c][combIdx[c]] = input + combLp[c] * feedback;
                    if (++combIdx[c] >= combs[c]) combIdx[c] = 0;
                }
                for (int a = 0; a < allpasses.Length; a++)
                {
                    float b = apBuf[a][apIdx[a]];
                    apBuf[a][apIdx[a]] = output + b * 0.5f;
                    output = b - output;
                    if (++apIdx[a] >= allpasses[a]) apIdx[a] = 0;
                }
                Data[i] = Data[i] * (1f - wet) + output * wet * 3f;
            }
            return this;
        }

        /// <summary>A gentle one-pole low-pass over the whole buffer (muffles: distance, walls).</summary>
        public SfxBuffer LowPass(float cutoff)
        {
            float c = Coef(cutoff), y = 0f;
            for (int i = 0; i < Data.Length; i++) { y += (Data[i] - y) * c; Data[i] = y; }
            return this;
        }

        /// <summary>Soft saturation: drive above 1 adds grit and weight.</summary>
        public SfxBuffer Saturate(float drive)
        {
            float norm = 1f / (float)System.Math.Tanh(drive);
            for (int i = 0; i < Data.Length; i++) Data[i] = (float)System.Math.Tanh(Data[i] * drive) * norm;
            return this;
        }

        /// <summary>Mixes other samples in at a time, optionally reversed (reverse = a swell that sucks in).</summary>
        public SfxBuffer Mix(float start, float[] samples, float gain, bool reverse = false)
        {
            int first = Index(start);
            for (int i = 0; i < samples.Length; i++)
                Add(first + i, samples[reverse ? samples.Length - 1 - i : i] * gain);
            return this;
        }

        /// <summary>Normalises to the peak and returns the samples.</summary>
        public float[] Finish(float peak = 0.9f)
        {
            Normalize(Data, peak);
            return Data;
        }

        /// <summary>
        /// For loops: the buffer must be `crossfade` seconds longer than the loop.
        /// The extra tail is blended into the start so the loop point is seamless.
        /// </summary>
        public float[] FinishLoop(float crossfade, float peak = 0.9f)
        {
            int fade = Index(crossfade);
            int length = Data.Length - fade;
            var output = new float[length];
            for (int i = 0; i < length; i++)
            {
                if (i < fade)
                {
                    float w = i / (float)fade;
                    output[i] = Data[i] * w + Data[length + i] * (1f - w);
                }
                else output[i] = Data[i];
            }
            Normalize(output, peak);
            return output;
        }

        // ---------------------------------------------------------------- helpers

        private static float Envelope(float t, float attack, float decay, float length)
        {
            float a = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
            float d = Mathf.Exp(-Mathf.Max(0f, t - attack) / Mathf.Max(decay, 0.0001f));
            float end = Mathf.Clamp01((length - t) / 0.005f); // avoid a click at the cut
            return a * d * end;
        }

        private static float Coef(float cutoff) =>
            1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Clamp(cutoff, 1f, Rate * 0.45f) / Rate);

        private void Add(int index, float value)
        {
            if (index >= 0 && index < Data.Length) Data[index] += value;
        }

        private static int Index(float seconds) => Mathf.RoundToInt(seconds * Rate);

        private static void Normalize(float[] samples, float peak)
        {
            float max = 0f;
            foreach (float s in samples) max = Mathf.Max(max, Mathf.Abs(s));
            if (max < 1e-6f) return;
            float gain = peak / max;
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
            // 1 ms fade-in so nothing starts with a pop.
            int fadeIn = Mathf.Min(samples.Length, Rate / 1000);
            for (int i = 0; i < fadeIn; i++) samples[i] *= i / (float)fadeIn;
        }

        /// <summary>Writes 16-bit mono PCM.</summary>
        public static void WriteWav(string path, float[] samples)
        {
            using (var stream = new FileStream(path, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);   // PCM
                writer.Write((short)1);   // mono
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                foreach (float s in samples)
                    writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            }
        }
    }
}
