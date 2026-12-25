using System;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Synthesised monster voices and gunshots for SoundBuilder.
    /// Voices work like a throat: a rough, irregular buzz (vocal folds with jitter and a
    /// sub-octave growl) plus breath noise, pushed through three moving resonances (the mouth)
    /// and overdriven. Low irregular buzz = growl and death rattle, high and noisy = shriek.
    /// </summary>
    internal static class CreatureSounds
    {
        private const float TwoPi = Mathf.PI * 2f;

        private struct Throat
        {
            public float length;
            public Func<float, float> pitch;     // Hz over 0..1 of the sound
            public Func<float, float> volume;    // 0..1 over 0..1
            public Vector3 mouthStart, mouthEnd; // three resonances in Hz
            public float rough;                  // 0 clean .. 1 torn apart
            public float growl;                  // sub-octave amount
            public float breath;                 // air in the voice
            public float drive;
        }

        private static SfxBuffer Voice(int seed, Throat v, float tail = 0.25f)
        {
            var b = new SfxBuffer(v.length + tail, seed);
            float phase = 0f, sub = 0f, period = 1f, strength = 1f, last = 0f;
            var low = new float[3];
            var band = new float[3];
            float[] gain = { 1f, 0.6f, 0.25f };
            // Flesh swallows the highs: without this the breath turns the voice into static.
            float airCut = 1f - Mathf.Exp(-TwoPi * 1800f / SfxBuffer.Rate);
            float throatCut = 1f - Mathf.Exp(-TwoPi * Mathf.Max(v.mouthStart.y, v.mouthEnd.y) * 2f / SfxBuffer.Rate);
            float airLow = 0f, out1 = 0f, out2 = 0f;
            b.Custom((t, white) =>
            {
                float u = Mathf.Clamp01(t / v.length);
                float f = v.pitch(u) * period;
                phase += f / SfxBuffer.Rate;
                sub += f * 0.5f / SfxBuffer.Rate;
                if (phase >= 1f)
                {
                    phase -= 1f;
                    period = 1f + white() * v.rough * 0.28f;                    // every pulse a different length
                    strength = 1f - Mathf.Abs(white()) * v.rough * 0.75f;       // and strength
                }
                if (sub >= 1f) sub -= 1f;
                float pulse = Mathf.Exp(-phase * 5f) * 2f - 0.4f;               // sharp glottal pulse
                float growl = (Mathf.Exp(-sub * 4f) * 2f - 0.5f) * v.growl;
                airLow += airCut * (white() - airLow);
                float air = airLow * v.breath * (0.35f + 0.65f * Mathf.Exp(-phase * 3f)) * 0.35f;
                float source = (pulse * strength + growl) * 0.5f;
                float edge = source - last;                                     // brighter, like lips radiating
                last = source;
                source = source * 0.6f + edge * 1.6f + air;

                Vector3 mouth = Vector3.Lerp(v.mouthStart, v.mouthEnd, u);
                float sum = source * 0.25f;
                for (int k = 0; k < 3; k++)
                {
                    float c = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(mouth[k], 6000f) / SfxBuffer.Rate);
                    low[k] += c * band[k];
                    float high = source - low[k] - 0.16f * band[k];
                    band[k] += c * high;
                    sum += band[k] * gain[k];
                }
                sum *= v.volume(u) * (t < v.length ? 1f : 0f);
                out1 += throatCut * (sum - out1);
                out2 += throatCut * (out1 - out2);
                return out2;
            });
            Normalise(b);
            return b.Saturate(v.drive);
        }

        private static void Normalise(SfxBuffer b)
        {
            float max = 0.0001f;
            foreach (float s in b.Data) max = Mathf.Max(max, Mathf.Abs(s));
            for (int i = 0; i < b.Data.Length; i++) b.Data[i] /= max;
        }

        private static float Swell(float u, float attack, float release) =>
            Mathf.SmoothStep(0f, 1f, u / attack) * Mathf.SmoothStep(0f, 1f, (1f - u) / release);

        private static SfxBuffer Room(this SfxBuffer b, float wet) => b.Reverb(0.55f, 0.55f, wet);

        internal static void Define(Dictionary<string, Func<float[]>> r)
        {
            for (int i = 1; i <= 3; i++)
            {
                int s = i;
                r["Enemies/Crawler_Idle_" + i] = () => CrawlerRattle(100 + s);
                r["Enemies/Crawler_Step_" + i] = () => CrawlerStep(130 + s);
                r["Enemies/Stalker_Idle_" + i] = () => StalkerBreath(140 + s);
                r["Enemies/Stalker_Step_" + i] = () => HeavyStep(170 + s, 1f);
                r["Enemies/Brute_Idle_" + i] = () => BruteRumble(200 + s);
                r["Enemies/Brute_Step_" + i] = () => HeavyStep(230 + s, 1.7f);
            }
            for (int i = 1; i <= 2; i++)
            {
                int s = i;
                float j = i == 1 ? 1f : 1.13f;
                r["Enemies/Crawler_Alert_" + i] = () => CrawlerShriek(110 + s, j);
                r["Enemies/Crawler_Attack_" + i] = () => Voice(112 + s, new Throat
                {
                    length = 0.55f, pitch = u => Mathf.Lerp(150f, 330f, Mathf.Sin(u * Mathf.PI)) * j, volume = u => Swell(u, 0.06f, 0.5f),
                    mouthStart = new Vector3(600f, 1500f, 2900f), mouthEnd = new Vector3(1100f, 2300f, 3800f), rough = 0.95f, growl = 0.9f, breath = 0.7f, drive = 3.2f,
                }).Click(0.42f, 1100f, 0.5f).Room(0.12f).Finish(0.95f); // jaws snap
                r["Enemies/Crawler_Hurt_" + i] = () => Voice(116 + s, new Throat
                {
                    length = 0.5f, pitch = u => Mathf.Lerp(520f, 210f, u) * j, volume = u => Swell(u, 0.03f, 0.7f),
                    mouthStart = new Vector3(950f, 2200f, 3600f), mouthEnd = new Vector3(500f, 1300f, 2700f), rough = 0.8f, growl = 0.6f, breath = 0.6f, drive = 2.8f,
                }).Room(0.12f).Finish(0.92f);
                r["Enemies/Stalker_Alert_" + i] = () => StalkerScream(145 + s, j);
                r["Enemies/Stalker_Attack_" + i] = () => Voice(150 + s, new Throat
                {
                    length = 0.75f, pitch = u => Mathf.Lerp(75f, 125f, Mathf.Sin(u * Mathf.PI)) * j, volume = u => Swell(u, 0.08f, 0.5f),
                    mouthStart = new Vector3(350f, 900f, 2300f), mouthEnd = new Vector3(750f, 1300f, 2700f), rough = 0.85f, growl = 1f, breath = 0.55f, drive = 3.4f,
                }).Room(0.14f).Finish(0.95f);
                r["Enemies/Stalker_Hurt_" + i] = () => Voice(155 + s, new Throat
                {
                    length = 0.7f, pitch = u => Mathf.Lerp(170f, 80f, u) * j, volume = u => Swell(u, 0.04f, 0.6f),
                    mouthStart = new Vector3(700f, 1250f, 2600f), mouthEnd = new Vector3(400f, 900f, 2200f), rough = 0.75f, growl = 0.8f, breath = 0.45f, drive = 3f,
                }).Room(0.14f).Finish(0.92f);
                r["Enemies/Brute_Alert_" + i] = () => BruteBellow(210 + s, j);
                r["Enemies/Brute_Attack_" + i] = () => Voice(214 + s, new Throat
                {
                    length = 1f, pitch = u => Mathf.Lerp(42f, 82f, Mathf.Sin(u * Mathf.PI)) * j, volume = u => Swell(u, 0.12f, 0.4f),
                    mouthStart = new Vector3(240f, 620f, 1700f), mouthEnd = new Vector3(520f, 950f, 2100f), rough = 0.8f, growl = 1.2f, breath = 0.6f, drive = 4f,
                }).Room(0.16f).Finish(0.97f);
                r["Enemies/Brute_Hurt_" + i] = () => Voice(218 + s, new Throat
                {
                    length = 0.85f, pitch = u => Mathf.Lerp(95f, 48f, u) * j, volume = u => Swell(u, 0.05f, 0.6f),
                    mouthStart = new Vector3(480f, 900f, 2000f), mouthEnd = new Vector3(260f, 640f, 1700f), rough = 0.7f, growl = 1f, breath = 0.45f, drive = 3.4f,
                }).Room(0.16f).Finish(0.93f);
            }
            r["Enemies/Crawler_Death_1"] = () => Dying(120, 1.9f, 480f, 38f, new Vector3(1000f, 2300f, 3600f), new Vector3(350f, 900f, 2200f));
            r["Enemies/Stalker_Death_1"] = () => Dying(160, 2.8f, 190f, 26f, new Vector3(800f, 1350f, 2700f), new Vector3(280f, 700f, 1900f));
            r["Enemies/Brute_Death_1"] = () => Dying(220, 3.4f, 105f, 18f, new Vector3(560f, 1000f, 2100f), new Vector3(200f, 520f, 1500f));
            r["Music/Near"] = NearMusic;
        }

        // ============================================================================ Crawler: wet, quick, insect-throated

        private static float[] CrawlerRattle(int seed)
        {
            var rnd = new SfxBuffer(0.01f, seed);
            float baseRate = rnd.Rand(26f, 40f), bend = rnd.Rand(1.2f, 1.9f);
            return Voice(seed, new Throat
            {
                length = 1.7f, pitch = u => baseRate * (1f + (bend - 1f) * Mathf.Sin(u * 7f)), volume = u => Swell(u, 0.25f, 0.4f) * (0.6f + 0.4f * Mathf.Sin(u * 19f)),
                mouthStart = new Vector3(650f, 1700f, 3100f), mouthEnd = new Vector3(420f, 1200f, 2600f), rough = 0.9f, growl = 0.3f, breath = 0.3f, drive = 2.2f,
            }).Bubbles(0.2f, 1.2f, 7, 0.1f).Room(0.15f).Finish(0.85f);
        }

        private static float[] CrawlerShriek(int seed, float j)
        {
            SfxBuffer b = Voice(seed, new Throat
            {
                length = 1.35f, pitch = u => (u < 0.25f ? Mathf.Lerp(190f, 640f, u * 4f) : Mathf.Lerp(640f, 360f, (u - 0.25f) / 0.75f)) * j * (1f + 0.05f * Mathf.Sin(u * 150f)),
                volume = u => Swell(u, 0.06f, 0.35f), mouthStart = new Vector3(800f, 1900f, 3300f), mouthEnd = new Vector3(1250f, 2700f, 4200f),
                rough = 0.85f, growl = 0.7f, breath = 0.75f, drive = 3.4f,
            }, 0.7f);
            b.Mix(0.02f, Voice(seed + 40, new Throat // a second, lower throat underneath
            {
                length = 1.2f, pitch = u => Mathf.Lerp(120f, 70f, u) * j, volume = u => Swell(u, 0.1f, 0.4f), mouthStart = new Vector3(500f, 1100f, 2500f),
                mouthEnd = new Vector3(380f, 900f, 2200f), rough = 1f, growl = 1f, breath = 0.3f, drive = 2.5f,
            }).Data, 0.45f);
            return b.Room(0.25f).Finish(0.97f);
        }

        private static float[] CrawlerStep(int seed)
        {
            var b = new SfxBuffer(0.26f, seed);
            b.Noise(0f, 0.09f, 0.001f, 0.018f, 1f, 90f, 900f);                      // a bare palm slapping down
            b.Sweep(0.005f, 0.09f, 1100f, 420f, 2f, 0.4f);                          // wet skin
            for (int i = 0; i < 3; i++) b.Click(b.Rand(0.02f, 0.13f), b.Rand(1300f, 2300f), b.Rand(0.12f, 0.3f)); // nails
            return b.Finish(0.75f);
        }

        // ============================================================================ Stalker: something that used to talk

        private static float[] StalkerBreath(int seed)
        {
            var rnd = new SfxBuffer(0.01f, seed);
            float j = rnd.Rand(0.88f, 1.14f);
            var b = new SfxBuffer(3.4f, seed);
            // The air dragged in, catching...
            b.Mix(0f, Voice(seed + 1, new Throat
            {
                length = 1.3f, pitch = u => Mathf.Lerp(20f, 34f, u) * j, volume = u => Swell(u, 0.5f, 0.15f) * 0.8f, mouthStart = new Vector3(420f, 1250f, 2500f) * j,
                mouthEnd = new Vector3(620f, 1650f, 2900f) * j, rough = 1f, growl = 0.1f, breath = 0.8f, drive = 1.6f,
            }).Data, 0.55f);
            // ...and let out through a ruined voice.
            b.Mix(1.45f, Voice(seed + 2, new Throat
            {
                length = 1.7f, pitch = u => Mathf.Lerp(74f, 48f, u) * j * (1f + 0.04f * Mathf.Sin(u * 40f)), volume = u => Swell(u, 0.2f, 0.6f),
                mouthStart = new Vector3(620f, 1050f, 2450f) * j, mouthEnd = new Vector3(330f, 800f, 2200f) * j, rough = 0.8f, growl = 0.9f, breath = 0.4f, drive = 2.4f,
            }).Data, 0.9f);
            return b.Room(0.2f).Finish(0.85f);
        }

        private static float[] StalkerScream(int seed, float j)
        {
            SfxBuffer b = Voice(seed, new Throat
            {
                length = 1.9f, pitch = u => Mathf.Lerp(78f, 150f, Mathf.Sin(Mathf.Min(u * 1.4f, 1f) * Mathf.PI * 0.5f)) * (1f - 0.35f * u) * j, volume = u => Swell(u, 0.08f, 0.35f),
                mouthStart = new Vector3(420f, 950f, 2400f), mouthEnd = new Vector3(850f, 1400f, 2800f), rough = 0.85f, growl = 1.1f, breath = 0.5f, drive = 3.8f,
            }, 0.9f);
            // A human scream buried inside it.
            b.Mix(0.12f, Voice(seed + 30, new Throat
            {
                length = 1.6f, pitch = u => Mathf.Lerp(410f, 530f, Mathf.Sin(u * Mathf.PI)) * j * (1f + 0.03f * Mathf.Sin(u * 60f)), volume = u => Swell(u, 0.15f, 0.5f),
                mouthStart = new Vector3(850f, 1500f, 2900f), mouthEnd = new Vector3(1000f, 1750f, 3200f), rough = 0.45f, growl = 0.3f, breath = 0.5f, drive = 2.5f,
            }).Data, 0.4f);
            return b.Room(0.28f).Finish(0.98f);
        }

        // ============================================================================ Brute: huge lungs

        private static float[] BruteRumble(int seed)
        {
            var rnd = new SfxBuffer(0.01f, seed);
            float j = rnd.Rand(0.88f, 1.12f);
            return Voice(seed, new Throat
            {
                length = 2.8f, pitch = u => Mathf.Lerp(38f, 26f, u) * j, volume = u => Swell(u, 0.3f, 0.5f), mouthStart = new Vector3(260f, 640f, 1700f) * j,
                mouthEnd = new Vector3(180f, 500f, 1500f) * j, rough = 0.75f, growl = 1f, breath = 0.55f, drive = 3f,
            }).Room(0.2f).Finish(0.88f);
        }

        private static float[] BruteBellow(int seed, float j)
        {
            SfxBuffer b = Voice(seed, new Throat
            {
                length = 2.6f, pitch = u => (u < 0.2f ? Mathf.Lerp(40f, 98f, u * 5f) : Mathf.Lerp(98f, 46f, (u - 0.2f) / 0.8f)) * j, volume = u => Swell(u, 0.08f, 0.4f),
                mouthStart = new Vector3(300f, 700f, 1900f), mouthEnd = new Vector3(560f, 980f, 2200f), rough = 0.8f, growl = 1.3f, breath = 0.55f, drive = 4.5f,
            }, 1.2f);
            b.Tone(0f, 1.6f, 62f * j, 34f, 0.05f, 0.7f, 0.4f);
            return b.Room(0.3f).Finish(0.98f);
        }

        private static float[] HeavyStep(int seed, float weight)
        {
            var b = new SfxBuffer(0.3f + 0.25f * weight, seed);
            float j = b.Rand(0.9f, 1.1f);
            b.Tone(0f, 0.3f * weight, 88f * j / Mathf.Sqrt(weight), 36f, 0.001f, 0.06f * weight, 0.9f);
            b.Noise(0f, 0.2f * weight, 0.001f, 0.03f * weight, 1f, 60f, 750f);
            b.Noise(0.05f, 0.25f, 0.03f, 0.07f, 0.22f, 900f, 3800f);                // the foot drags
            b.Sweep(0.02f, 0.12f, 700f, 260f, 2f, 0.25f);
            return b.Saturate(1.4f).Finish(0.9f);
        }

        private static float[] Dying(int seed, float length, float from, float to, Vector3 mouthStart, Vector3 mouthEnd)
        {
            return Voice(seed, new Throat
            {
                length = length, pitch = u => Mathf.Lerp(from, to, Mathf.Pow(u, 0.45f)), volume = u => Swell(u, 0.02f, 0.55f) * (u > 0.45f ? 0.65f + 0.35f * Mathf.Sin(u * 45f) : 1f),
                mouthStart = mouthStart, mouthEnd = mouthEnd, rough = 0.9f, growl = 0.8f, breath = 0.5f, drive = 3f,
            }, 0.6f).Bubbles(length * 0.4f, length * 0.5f, 16, 0.18f).Room(0.2f).Finish(0.93f);
        }

        // ============================================================================ guns

        /// <summary>
        /// A gunshot indoors: crack, blast, chest thump and the slap of the walls, all driven hard
        /// so the average level is high (loud), not only the first peak.
        /// weight: 0.6 SMG, 1 pistol, 1.5 revolver, 2 shotgun.
        /// </summary>
        internal static float[] Gunshot(int seed, float weight)
        {
            var b = new SfxBuffer(0.55f + 0.55f * weight, seed);
            float j = b.Rand(0.94f, 1.06f);
            b.Noise(0f, 0.05f, 0.0002f, 0.005f, 1.5f, 1600f, 13000f);                                // crack
            b.Noise(0f, 0.18f + 0.12f * weight, 0.0004f, 0.022f + 0.022f * weight, 2.2f, 110f, 5200f); // blast
            b.Tone(0f, 0.22f + 0.12f * weight, 165f * j / Mathf.Sqrt(weight), 48f, 0.0004f, 0.035f + 0.035f * weight, 1.7f); // thump
            b.Tone(0f, 0.1f, 420f * j / Mathf.Sqrt(weight), 170f, 0.0003f, 0.016f, 0.9f);            // audible on small speakers
            foreach (float t in new[] { 0.021f, 0.037f, 0.061f })                                    // walls
                b.Noise(t * j, 0.12f, 0.0006f, 0.02f, 0.75f, 250f, 4200f);
            b.Noise(0.01f, 0.5f + 0.5f * weight, 0.02f, 0.1f + 0.1f * weight, 0.4f, 90f, 2200f);     // rolling tail
            return b.Saturate(2.4f).Reverb(0.5f, 0.45f, 0.2f).Saturate(1.5f).Finish(0.99f);
        }

        // ============================================================================ "near" music

        /// <summary>
        /// Plays when something is close, whether or not it knows about you: a quivering string
        /// cluster a semitone wide, a thin whine that never settles, and slow breathing that isn't yours (24 s loop).
        /// </summary>
        private static float[] NearMusic()
        {
            const float loop = 24f, fade = 2f;
            var b = new SfxBuffer(loop + fade, 155);
            float[] cluster = { 73.4f, 77.8f, 103.8f, 155.6f, 164.8f };
            var ph = new float[cluster.Length];
            float w1 = 0f, w2 = 0f, trem = 0f;
            b.Custom((t, white) =>
            {
                trem += TwoPi * (6.5f + 2.5f * Mathf.Sin(TwoPi * t / 5.3f)) / SfxBuffer.Rate;
                float shiver = 0.55f + 0.45f * Mathf.Sin(trem);
                float s = 0f;
                for (int k = 0; k < cluster.Length; k++)
                {
                    ph[k] += TwoPi * cluster[k] * (1f + 0.005f * Mathf.Sin(TwoPi * (0.31f + 0.13f * k) * t + k)) / SfxBuffer.Rate;
                    float p = ph[k];
                    float swell = 0.45f + 0.55f * Mathf.Sin(TwoPi * t * (k + 1) / loop + k * 1.7f);
                    s += (Mathf.Sin(p) + 0.6f * Mathf.Sin(2f * p) + 0.45f * Mathf.Sin(3f * p) + 0.3f * Mathf.Sin(5f * p)) * Mathf.Max(0f, swell);
                }
                w1 += TwoPi * (1245f + 22f * Mathf.Sin(TwoPi * 0.17f * t)) / SfxBuffer.Rate;
                w2 += TwoPi * (1319f - 30f * Mathf.Sin(TwoPi * 0.11f * t)) / SfxBuffer.Rate;
                float whine = (Mathf.Sin(w1) + Mathf.Sin(w2)) * 0.02f * (0.4f + 0.6f * Mathf.Sin(TwoPi * t * 2f / loop));
                return s * 0.07f * shiver + whine;
            });
            for (float t = 0.6f; t < loop - 2.5f; t += b.Rand(3.1f, 4f))
            {
                b.Sweep(t, 1.3f, 480f, 1050f, 2.2f, 0.42f);          // in
                b.Sweep(t + 1.5f, 1.5f, 800f, 330f, 1.8f, 0.5f);     // out
            }
            for (float t = 0.3f; t < loop; t += b.Rand(1.25f, 1.6f)) // a slow pulse that drags
                b.Tone(t, 0.35f, 66f, 33f, 0.004f, 0.11f, 0.45f).Tone(t, 0.1f, 170f, 90f, 0.002f, 0.03f, 0.2f);
            for (int i = 0; i < 4; i++)                              // nails on steel
                b.Sweep(b.Rand(1f, loop - 3f), b.Rand(1.2f, 2.2f), b.Rand(1700f, 2500f), b.Rand(1300f, 1900f), 45f, 0.35f);
            return b.LowPass(6500f).Reverb(0.88f, 0.5f, 0.35f).FinishLoop(fade, 0.8f);
        }
    }
}
