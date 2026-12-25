using UnityEngine;

namespace HorrorGame.Weapons
{
    public enum MeleeStyle { OneHand, TwoHands }

    /// <summary>
    /// How a pipe or an axe is held and swung, as a few key poses in front of the camera. A pose says
    /// where the main hand is, where the handle points (towards the head of the weapon) and which way
    /// the striking edge faces. Metres, x right, y up, z away from the player.
    /// </summary>
    public static class MeleeMotion
    {
        private readonly struct Key
        {
            public readonly Vector3 hand;
            public readonly Quaternion turn;

            public Key(Vector3 hand, Vector3 shaft, Vector3 edge)
            {
                this.hand = hand;
                // The handle is the weapon's +y, the edge its +z.
                turn = Quaternion.LookRotation(shaft, -edge) * Quaternion.Euler(90f, 0f, 0f);
            }

            public static Key Mix(Key a, Key b, float t) => new Key(Vector3.LerpUnclamped(a.hand, b.hand, t), Quaternion.SlerpUnclamped(a.turn, b.turn, t));
            private Key(Vector3 hand, Quaternion turn) { this.hand = hand; this.turn = turn; }
        }

        private readonly struct Swing
        {
            public readonly Key ready, strike, through;
            public Swing(Key ready, Key strike, Key through) { this.ready = ready; this.strike = strike; this.through = through; }
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly Key OneHandRest = new Key(V(0.23f, -0.25f, 0.44f), V(-0.2f, 0.9f, 0.3f), V(-0.25f, -0.3f, 0.95f));
        private static readonly Key TwoHandRest = new Key(V(0.2f, -0.2f, 0.42f), V(0.2f, 0.85f, 0.42f), V(-0.25f, -0.4f, 0.9f));

        private static readonly Swing[] OneHand =
        {
            // From over the right shoulder down across to the left.
            new Swing(new Key(V(0.33f, -0.03f, 0.34f), V(0.5f, 0.75f, -0.45f), V(-0.55f, 0.3f, 0.75f)),
                      new Key(V(0.08f, -0.13f, 0.54f), V(-0.12f, 0.3f, 0.95f), V(-0.85f, -0.5f, 0.05f)),
                      new Key(V(-0.2f, -0.22f, 0.46f), V(-0.85f, -0.12f, 0.5f), V(-0.4f, -0.75f, -0.5f))),
            // Back again from the left.
            new Swing(new Key(V(-0.14f, -0.1f, 0.38f), V(-0.8f, 0.6f, -0.1f), V(0.1f, 0.2f, 0.95f)),
                      new Key(V(0.06f, -0.15f, 0.54f), V(0f, 0.22f, 0.97f), V(0.9f, -0.35f, 0.05f)),
                      new Key(V(0.27f, -0.17f, 0.46f), V(0.85f, 0.15f, 0.5f), V(0.4f, -0.4f, -0.8f))),
        };

        private static readonly Swing[] TwoHands =
        {
            // Overhead, straight down.
            new Swing(new Key(V(0.13f, 0.06f, 0.36f), V(0.2f, 0.8f, -0.55f), V(-0.05f, 0.55f, 0.8f)),
                      new Key(V(0.07f, -0.14f, 0.5f), V(-0.06f, 0.3f, 0.95f), V(0f, -0.95f, 0.3f)),
                      new Key(V(0.0f, -0.27f, 0.46f), V(-0.15f, -0.12f, 0.95f), V(0f, -0.85f, -0.5f))),
            // A wide cut from the right.
            new Swing(new Key(V(0.32f, -0.06f, 0.34f), V(0.75f, 0.55f, -0.35f), V(-0.35f, 0.1f, 0.9f)),
                      new Key(V(0.06f, -0.15f, 0.5f), V(-0.1f, 0.2f, 0.97f), V(-0.95f, -0.2f, 0f)),
                      new Key(V(-0.18f, -0.19f, 0.46f), V(-0.8f, 0.05f, 0.6f), V(-0.45f, -0.35f, -0.8f))),
        };

        public static int Count(MeleeStyle style) => Set(style).Length;
        private static Swing[] Set(MeleeStyle style) => style == MeleeStyle.OneHand ? OneHand : TwoHands;

        /// <summary>The pose for holding the weapon still. grip: where the main hand holds it, in the model's own space.</summary>
        public static void Rest(MeleeStyle style, Vector3 grip, out Vector3 position, out Quaternion rotation) =>
            Place(style == MeleeStyle.OneHand ? OneHandRest : TwoHandRest, grip, out position, out rotation);

        /// <summary>
        /// The pose at a moment of a swing. hit: when the blow lands; total: when the weapon is back.
        /// stopped: it hit something, so it stops dead there instead of swinging through.
        /// </summary>
        public static void Evaluate(MeleeStyle style, int swing, float time, float hit, float total, bool stopped, Vector3 grip,
            out Vector3 position, out Quaternion rotation)
        {
            Key rest = style == MeleeStyle.OneHand ? OneHandRest : TwoHandRest;
            Swing s = Set(style)[swing % Set(style).Length];
            float raised = hit * (style==MeleeStyle.OneHand ? .46f:.64f), stop = stopped ? hit + 0.09f : hit + 0.13f;
            Key key;
            if (time < raised) key = Key.Mix(rest, s.ready, Out(time / raised));
            else if (time < hit) { float t = (time - raised) / (hit - raised); key = Key.Mix(s.ready, s.strike, t*t*(1.75f-.75f*t)); }
            else if (stopped)
            {
                // A short shudder where it struck, then back.
                if (time < stop) { float t = (time - hit) / 0.09f; key = Key.Mix(s.strike, s.ready, 0.09f * Mathf.Sin(t * Mathf.PI)); }
                else key = Key.Mix(s.strike, rest, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(stop, total, time)));
            }
            else if (time < stop) key = Key.Mix(s.strike, s.through, Out((time - hit) / (stop - hit)));
            else key = Key.Mix(s.through, rest, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(stop + 0.03f, total, time)));
            Place(key, grip, out position, out rotation);
            // Wrist leads the strike and then rolls away before recovering.
            float arc = Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/Mathf.Max(.01f,hit)));
            float recovery = Mathf.Sin(Mathf.PI*Mathf.InverseLerp(hit,total,time));
            float side = swing%2==0 ? 1f:-1f;
            position += new Vector3(side*.034f*arc,.026f*arc-.035f*recovery,-.032f*arc);
            rotation *= Quaternion.Euler(-5f*arc,side*4f*recovery,side*(10f*arc-7f*recovery));
        }

        private static float Out(float t) => 1f - (1f - t) * (1f - t);

        private static void Place(Key key, Vector3 grip, out Vector3 position, out Quaternion rotation)
        {
            rotation = key.turn;
            position = key.hand - key.turn * grip;
        }
    }
}
