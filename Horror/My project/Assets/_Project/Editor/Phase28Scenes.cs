using System.Collections.Generic;
using System.Linq;
using HorrorGame.Story;
using UnityEditor;
using UnityEngine;
using Shot = HorrorGame.Story.IntroSequence.Shot;
using Cue = HorrorGame.Story.IntroSequence.Cue;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The fifteen scenes of the script (Docs/Phase28_Story.md) and the last scenes of the two other endings: what is seen, and
    /// what is said. Change a line here, then record it (see VoiceLines). Where a scene is started is in Phase28Places.
    /// </summary>
    internal static class Phase28Scenes
    {
        /// <summary>One shot while it is being written. Lines follow each other; the shot lasts at least until the last one is over.</summary>
        internal sealed class Take
        {
            private Shot shot;
            private readonly List<Cue> cues = new List<Cue>();
            private float at = 0.6f;
            private bool spoken;

            /// <summary>Who is talking, when a scene doesn't call them anything else.</summary>
            private static readonly Dictionary<string, string> names = new Dictionary<string, string>
            {
                ["boytom"] = "TOM, AGE 8", ["boy"] = "DANNY, AGE 4", ["emil"] = "DAD", ["many"] = "THE WALL", ["listener"] = "CRAWLER", ["krall"] = "WARDEN", ["ilse"] = "WOMAN'S VOICE",
                ["ilse_tape"] = "ILSE", ["peter_tape"] = "PETER", ["emil_tape"] = "EMIL", ["miner_tape"] = "MINER", ["interviewer"] = "INTERVIEWER", ["letter"] = "TOM'S LETTER", ["tomclear"] = "TOM",
            };

            public Take(float seconds) { shot.seconds = seconds; shot.caption = ""; shot.page = ""; shot.ask = ""; }

            public Take See(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float fov = 0f)
            {
                shot.showWorld = true;
                (shot.from, shot.to, shot.lookFrom, shot.lookTo, shot.fieldOfView) = (from, to, lookFrom, lookTo, fov);
                return this;
            }

            public Take Cut() { shot.cut = true; return this; }
            public Take Shake(float s) { shot.shake = s; return this; }
            public Take Roll(float degrees) { shot.roll = degrees; return this; }
            public Take Counter(int from, int to) { shot.counter = new Vector2Int(from, to); return this; }
            public Take Page(string text) { shot.page = text; return this; }
            public Take Ask(string text) { shot.ask = text; return this; }
            public Take Silence() { shot.silence = true; return this; }
            public Take Show(params string[] props) { shot.show = props.Select(Prop).Where(p => p != null).ToArray(); return this; }
            public Take Wait(float seconds) { at += seconds; return this; }

            /// <summary>A sound, not a line. It doesn't hold up what follows.</summary>
            public Take Sound(AudioClip clip, float volume = 1f, float after = 0f, float side = 0f)
            {
                cues.Add(new Cue { at = at + after, clip = clip, volume = volume, side = side, caption = "" });
                return this;
            }

            public Take Say(string who, string voice, string text, float mood = 0.6f, float gap = 0.35f, float side = 0f, float volume = 1f)
            {
                AudioClip clip = VoiceLines.Clip(voice, text, mood);
                at += spoken ? gap : 0f;
                spoken = true;
                if (who == "" && names.TryGetValue(voice, out string named)) who = named;
                string words = text.Replace("|", " ");
                cues.Add(new Cue { at = at, clip = clip, volume = volume, side = side, caption = who == "" ? words : $"<color=#9FB8AE>{who}</color>   {words}" });
                at += clip != null ? clip.length : UI.SubtitleUI.ReadingTime(words);
                shot.seconds = Mathf.Max(shot.seconds, at + 0.9f);
                return this;
            }

            public Take Dan(string text, float mood = 0.8f, float gap = 0.35f) => Say("DAN", "dan", text, mood, gap);
            public Take Tom(string fragments, float gap = 0.35f) => Say("TOM", "tom", fragments, 0.5f, gap);
            /// <summary>Extra time after the last word.</summary>
            public Take Hold(float seconds) { shot.seconds = Mathf.Max(shot.seconds, at + seconds); return this; }

            public Shot Done() { shot.cues = cues.OrderBy(c => c.at).ToArray(); return shot; }
        }

        /// <summary>Things that are only there during a scene, by name. Filled in by Phase28Places; empty while lines are being listed.</summary>
        internal static readonly Dictionary<string, GameObject> props = new Dictionary<string, GameObject>();
        private static GameObject Prop(string name)
        {
            if (props.TryGetValue(name, out GameObject go)) return go;
            if (props.Count > 0) Debug.LogError("[Phase 28] No prop called " + name);
            return null;
        }

        private static Take New(float seconds) => new Take(seconds);
        private static AudioClip H(string name) => HorrorSounds.Clip(name);
        private static AudioClip S(string name) => SoundBuilder.Load(name);
        internal static AudioClip Hum(string who) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/Hum/hum_{who}.wav");
        private static Shot[] Film(params Take[] takes) => takes.Select(t => t.Done()).ToArray();

        internal static Vector3 F(float x, float y, float z) => new Vector3(-200f + x, y, z);
        internal static Vector3 At(int level, float x, float y, float z) => new Vector3((level == 3 ? 0f : level == 4 ? 60f : level == 5 ? 120f : 180f) + x, y, z);
        internal static Vector3 W(float x, float y, float z) => new Vector3(240f + x, y, z);
        internal static Vector3 D(float x, float y, float z) => new Vector3(300f + x, y, z);

        // Where things are that both files need.
        internal static readonly Vector3 Phone = new Vector3(4.72f, 0.8f, 5.42f), CrawlerFrom = new Vector3(2.4f, 0f, 2.6f), CrawlerTo = new Vector3(4.55f, 0f, 4f);
        internal static readonly Vector3 Plate1At = new Vector3(61.55f, 1.28f, -5.99f), Plate2At = new Vector3(118.51f, -1.72f, 3.1f);
        internal static readonly Vector3 BedFoot = new Vector3(228.7f, 0.62f, 32.05f), Card = new Vector3(228.72f, 0.9f, 31.93f);
        /// <summary>Where somebody looks from who stands there as a figure. forward = nearer to what he looks at.</summary>
        /// <summary>A marked bone of one of the figures in a prop (the first, the second...).</summary>
        private static Vector3 Spot(string prop, string mark, int which = 0)
        {
            GameObject g = Prop(prop);
            return g == null ? Vector3.zero : g.GetComponentsInChildren<Transform>(true).Where(t => t.name == "At_" + mark).ElementAt(which).position + (mark == "Head" ? Vector3.up * 0.08f : Vector3.zero);
        }

        private static Vector3 Eyes(string prop, float forward = 0f)
        {
            GameObject g = Prop(prop);
            if (g == null) return Vector3.zero;
            Transform head = g.GetComponentsInChildren<Transform>(true).First(t => t.name == "At_Head");
            float s = head.lossyScale.y;
            return head.position + (Vector3.up * 0.1f + head.parent.forward * (0.15f + forward)) * s;
        }

        internal static GameObject Child(Transform of, string name) => of.GetComponentsInChildren<Transform>(true).First(t => t.name == name).gameObject;

        internal const string Letter1 = "Danny, it's Tom. I'm on Six and the door is locked from my side. I can't get out, and I'm not going to try.",
            Letter2 = "Don't come down. I got you out once already. You won't remember. You were humming the whole way up.",
            Letter3 = "If you hear me calling, it isn't me. It only has the words we gave it, and I'm saying these out loud because it's quiet down here and I'm scared.",
            Letter4 = "So listen. The only way out is up. Down is what it wants. Please. Don't come back to me.",
            Letter5 = "I let go of your hand once. I didn't this time. Go home, Danny.";

        /// <summary>Everything that is spoken in a scene, for the recording script.</summary>
        internal static void AllLines()
        {
            props.Clear();
            Tape(); Waking(); Roadblock(); Listener(); Seventeen(); Meeting(); Hale(); Tucked(); Plate1(); Plate2(); Krall(); Tom(); Plate3(); Dawn(); SecondTape(); BedSeventeen(); NeverAnswer();
        }

        // ============================================================================ 1, 2

        /// <summary>Harrow, 1987. A black screen and the counter of a tape recorder.</summary>
        internal static Shot[] Tape() => Film(
            New(6f).Counter(0, 34).Sound(H("TapeHiss"), 0.4f).Wait(1.2f)
                .Say("", "ilse_tape", "Harrow, nineteen eighty-seven. The microphone is going down.", 0.4f)
                .Say("", "peter_tape", "Say something nice to it, Emil.", 0.5f, 0.7f),
            New(5f).Cut().Counter(35, 62).Sound(H("TapeHiss"), 0.4f)
                .Say("", "emil_tape", "Hello, hole! Anybody home?", 0.9f)
                .Say("", "miner_tape", "Ask it if it wants a cigarette!", 0.9f, 0.25f)
                .Say("", "peter_tape", "Don't. What if it says yes?", 0.6f, 0.4f)
                .Say("", "ilse_tape", "Quiet, please. We're recording.", 0.4f, 0.5f),
            New(4.5f).Cut().Counter(66, 72).Sound(H("TapeHiss"), 0.4f).Hold(3.5f),
            New(3.2f).Cut().Counter(1290, 3368).Sound(H("TapeSpool"), 0.8f, -0.5f),
            New(7f).Cut().Counter(3371, 3400).Sound(H("TapeHiss"), 0.45f, -0.5f).Sound(Hum("child"), 0.3f, 1.5f).Wait(1.8f)
                .Say("", "emil_tape", "Anybody home?|Hello, hole!|Anybody home?", 0.5f, 0.35f, -0.6f)
                .Say("", "ilse_tape", "Quiet, please.|We're recording.|Quiet, please.", 0.5f, 0.6f, 0.6f)
                .Say("", "peter_tape", "It says yes.", 0.5f, 1.1f).Hold(4f));

        /// <summary>Wet leaves, two days later.</summary>
        internal static Shot[] Waking() => Film(
            New(5f).Cut().See(F(-18.3f, 0.32f, 3.6f), F(-18.3f, 0.34f, 3.62f), F(-18.12f, 0.6f, 4.05f), F(-18.1f, 0.62f, 4.05f), 60f).Show("Waking_Hand").Roll(14f)
                .Dan("Where... where am I? Oh God. My head.", 0.8f).Wait(0.2f).Sound(H("Radio_Static"), 0.5f),
            New(7f).Cut().See(F(-18.3f, 0.34f, 3.62f), F(-18.3f, 0.36f, 3.63f), F(-18.14f, 0.66f, 4.05f), F(-18.12f, 0.64f, 4.05f), 54f).Show("Waking_Radio").Roll(9f)
                .Tom("Danny.|It's Tom.|I'm on Six.|I can't get out.|The only way out is|down.|Come down to me.|Please.").Hold(1.6f));

        // ============================================================================ 3

        internal static Shot[] Roadblock() => Film(
            New(6f).See(F(16.5f, 1.5f, 50.8f), F(17f, 1.5f, 50.6f), F(24f, 1.2f, 46.6f), F(25f, 1.2f, 46.4f), 42f).Show("Road_Miner", "Road_Soldiers", "Road_Light")
                .Say("SOLDIER", "soldier", "Stop! Hands where I can see them! What's your name?", 1f).Hold(1.4f),
            New(4f).Cut().See(F(21.8f, 1.5f, 48.2f), F(22f, 1.5f, 48.1f), F(24.2f, 1.6f, 46.6f), F(24.2f, 1.62f, 46.6f), 38f).Show("Road_MinerStill", "Road_Soldiers", "Road_Light")
                .Say("MINER", "soldier", "What's your name? What's your name?", 0.5f).Hold(0.7f),
            New(3.2f).Cut().See(F(16.5f, 1.5f, 50.8f), F(16.5f, 1.45f, 50.8f), F(25f, 1.2f, 46.4f), F(25f, 0.9f, 46.4f), 42f).Show("Road_MinerDead", "Road_Soldiers", "Road_Light").Shake(0.006f)
                .Sound(H("Shot"), 1f, -0.55f),
            New(7f).Cut().See(F(23.5f, 1.55f, 48.6f), F(24.2f, 1.55f, 48.3f), F(26.6f, 1.6f, 46.6f), F(26.6f, 1.6f, 46.6f), 36f).Show("Road_MinerDead", "Road_Soldiers", "Road_Light")
                .Sound(Hum("soldier"), 0.9f, 0.9f).Wait(3f).Say("SOLDIER", "medic", "Miller? Hey. Miller. What is that you're singing?", 0.8f).Hold(1.8f));

        // ============================================================================ 5

        internal static Shot[] Listener() => Film(
            New(6f).See(At(3, 2f, 1.2f, 5.6f), At(3, 2.05f, 1.15f, 5.5f), At(3, 3.4f, 0.6f, 4f), At(3, 4f, 0.7f, 4.9f), 62f).Show("Office_Crawler").Sound(H("Phone_Ring"), 0.9f, 0.2f).Sound(H("Crawler_Tap"), 0.8f, 0.8f)
                .Wait(2.6f).Dan("Don't move. Don't breathe.", 0.95f).Hold(1.5f),
            New(3.4f).Cut().See(At(3, 3.4f, 1.6f, 4.2f), At(3, 3.5f, 1.55f, 4.2f), At(3, 4.7f, 0.8f, 5.3f), At(3, 4.7f, 0.8f, 5.3f), 50f).Show("Office_Reaches").Sound(H("Phone_Ring"), 0.9f, -0.4f).Sound(H("Phone_Lift"), 1f, 2.2f),
            New(8f).Cut().See(Spot("Office_Listens", "Head") + new Vector3(-0.95f, 0.25f, 0.15f), Spot("Office_Listens", "Head") + new Vector3(-0.8f, 0.2f, 0.2f), Spot("Office_Listens", "Head"), Spot("Office_Listens", "Head"), 46f).Show("Office_Listens")
                .Say("", "listener", "Night shift, go ahead.", 0.4f).Hold(4.6f),
            New(6f).See(At(3, 2.9f, 1.5f, 3.7f), At(3, 2.6f, 1.6f, 3.3f), At(3, 4.6f, 0.9f, 5.1f), At(3, 4.6f, 0.9f, 5.1f), 50f).Show("Office_Listens")
                .Wait(1.2f).Say("", "listener", "Night shift, go ahead.", 0.4f).Hold(2f));

        // ============================================================================ 6, 7

        /// <summary>The cable snaps on the way to Sublevel 5. The Ward finds him first.</summary>
        internal static Shot[] Seventeen() => Film(
            New(3.6f).Shake(0.02f).Sound(H("Lift_Crash"), 1f, -0.5f),
            New(6f).See(W(-3.4f, 1.55f, 20.6f), W(-3.5f, 1.55f, 20.5f), W(-9.4f, 1.1f, 21.4f), W(-9.2f, 1.1f, 20.6f), 44f).Show("Ward_Hatch", "Ward_KrallWalks").Sound(H("Keys_1"), 0.6f)
                .Say("", "krall", "Fourteen. Fifteen.", 0.4f, 0.4f).Hold(1f),
            New(6f).Cut().See(W(-4.6f, 1.5f, 20.2f), W(-4.8f, 1.5f, 20.1f), W(-9.4f, 1.3f, 17.4f), W(-9.6f, 1.1f, 17.4f), 40f).Show("Ward_KrallBed")
                .Say("", "krall", "Sixteen.", 0.4f).Say("", "ilse", "Josef. Please. We're tired.", 0.6f, 0.8f, 0.5f, 0.8f).Hold(1.2f),
            New(5f).See(W(-3.4f, 1.55f, 20.6f), W(-3.3f, 1.55f, 20.6f), W(-8.8f, 1.3f, 21f), W(-8.8f, 1.6f, 21f), 26f).Show("Ward_Hatch", "Ward_KrallTurns")
                .Say("", "krall", "Seventeen.", 0.4f).Hold(2.2f),
            New(2.2f).Sound(H("CellDoor"), 0.8f),
            New(6f).See(W(-11.32f, 0.98f, 33.75f), W(-11.3f, 1.02f, 33.7f), W(-11.25f, 0.95f, 31.7f), W(-11.2f, 1f, 31.8f), 58f).Show("Bed_Tucked").Roll(-8f)
                .Dan("What... what is this? Whose blanket is this?", 0.9f).Hold(1f),
            New(6f).Cut().See(W(-11.3f, 1.4f, 33f), W(-11.28f, 1.3f, 32.8f), W(-11.28f, 0.9f, 31.95f), W(-11.28f, 0.9f, 31.95f), 34f).Show("Bed_Tucked", "Bed_Radio")
                .Wait(1.4f).Dan("Varga, D. Admitted...", 0.8f).Say("TOM", "tom", "Don't read that, Danny.", 0.5f, 0.15f).Hold(1.8f));

        /// <summary>He comes round the corner while the player is still at the door.</summary>
        internal static Shot[] Meeting() => Film(
            New(5f).See(W(-1.2f, 1.6f, 29.2f), W(-1.1f, 1.6f, 29.1f), W(0f, 1.5f, 16f), W(0f, 1.6f, 18f), 46f).Show("Ward_KrallCorridor").Sound(H("Keys_1"), 0.8f)
                .Say("", "ilse", "Hide. He only wants to put you to bed. He doesn't know what his hands do.", 0.8f, 0.3f, 0.5f)
                .Say("", "krall", "Seventeen.", 0.4f, 0.4f));

        /// <summary>The first time he would have killed the player.</summary>
        internal static Shot[] Tucked() => Film(
            New(4f).Sound(H("Keys_1"), 0.7f).Say("", "krall", "There, now. There, now.", 0.4f).Hold(0.6f),
            New(6f).See(W(-11.32f, 0.98f, 33.75f), W(-11.3f, 1f, 33.72f), W(-10.1f, 1.7f, 31.4f), W(-10.1f, 1.75f, 31.4f), 56f).Roll(-10f).Show("Bed_Tucked", "Bed_Krall")
                .Say("", "krall", "Seventeen. That's all of you. Lights out.", 0.4f)
                .Say("", "ilse", "He won't be so careful the next time.", 0.7f, 0.9f, 0.5f).Sound(H("CellDoor"), 0.7f, 0.3f).Hold(1.5f));

        // ============================================================================ 8

        internal static Shot[] Hale() => Film(
            New(5f).See(W(3.2f, 1.6f, 9.6f), W(4.6f, 1.6f, 8.4f), W(8f, 1.1f, 4.4f), W(8f, 1.1f, 4.4f), 50f)
                .Dan("You're alive. Are you a doctor? Please, my brother's down there, he's on the radio. Tom, I found somebody!", 0.95f).Hold(1f),
            New(6f).Cut().See(W(8f, 1.45f, 6.9f), W(8f, 1.42f, 6.75f), W(8f, 1.12f, 4.5f), W(8f, 1.12f, 4.5f), 36f).Wait(0.6f).Sound(H("Pen"), 0.9f).Hold(4.6f),
            New(6.5f).Cut().Page("I AM DR. HALE.\nI RAN THIS WARD.\nTHE BLAST MADE ME DEAF.\nWRITE TO ME."),
            New(4.5f).Cut().Page("WHO ARE YOU\nTALKING TO?"),
            New(8f).See(W(7.86f, 1.42f, 6.3f), W(7.86f, 1.36f, 6.2f), W(7.86f, 0.9f, 5.6f), W(7.86f, 0.9f, 5.6f), 34f).Show("Hale_Radio")
                .Dan("My brother. Listen. He's right here.", 0.8f).Tom("Danny.|Come down.", 0.6f).Wait(0.6f).Dan("There's no battery. It's... it's just dust. It's green.", 0.95f).Hold(1f),
            New(5f).Cut().See(W(8f, 1.42f, 6.75f), W(8f, 1.42f, 6.7f), W(8f, 1.12f, 4.5f), W(8f, 1.14f, 4.5f), 28f).Tom("Danny.|Danny.|Come down to me.|Please.").Wait(0.3f).Sound(H("Pen"), 0.9f).Hold(3.6f),
            New(5f).Cut().Page("IT NEVER NEEDED\nTHE RADIO."));

        /// <summary>Written for whoever asks, afterwards. The voice has nothing to say to any of it: it can't hear a pen.</summary>
        internal static readonly string[] HalePages =
        {
            "Dr. Hale. I was the doctor of this place for thirty years. I kept the people IT had changed, behind these doors, and I wrote down what they told me.",
            "I have been deaf since the blast. IT calls people with voices, and I can't hear one. That is why I am still me. You are not so lucky.",
            "You were my first patient, Danny. 1987. Four years old, fifty-five minutes alone in the dark with IT. You told IT your name.",
            "It has only the words it has heard. ASK IT ABOUT TODAY. It will not be able to tell you.",
            "Every time you answer, you teach it. Every time you hum, too. The ones who listened go quiet when you hum. So does it: it is taking notes.",
            "The plates want an unchanged hand. I have looked at every hand down here. Yours is the last one.",
            "Your brother came through here two nights ago. He carried you to the cage. He never came back up.",
            "I signed you fit to go home. I knew better. IT has been calling you ever since. I am sorry.",
            "GO UP. NOT DOWN.",
        };

        // ============================================================================ 9, 10

        internal static Shot[] Plate1() => Film(
            New(3.4f).See(Eyes("Plate1_Hand", -0.05f), Eyes("Plate1_Hand"), Plate1At, Plate1At, 58f).Show("Plate1_Hand").Sound(H("Plate"), 0.9f),
            New(5f).Cut().See(Eyes("Plate1_Hand"), Eyes("Plate1_Hand", 0.05f), Plate1At, Plate1At, 50f).Show("Plate1_Hand").Silence(),
            New(4f).Cut().See(Eyes("Plate1_Hand", 0.05f), Eyes("Plate1_Hand", 0.03f), Plate1At, Plate1At, 50f).Show("Plate1_Hand").Sound(H("PlateOpen"), 0.9f, -0.5f)
                .Wait(0.4f).Say("", "echo", "It's done.", 0.7f, 0f, -0.9f).Dan("It's done.", 0.7f, 0.25f).Hold(1.2f),
            New(4f).See(At(4, 1.45f, 1.6f, -5.2f), At(4, 1.45f, 1.6f, -5.2f), At(4, 0.6f, 1.4f, 2f), At(4, 0.2f, 1.4f, 3f), 55f).Shake(0.003f).Hold(2f));

        /// <summary>Harrow, 1987, from the height of a boy of four. The player has to answer.</summary>
        internal static Shot[] Plate2() => Film(
            New(3f).See(Eyes("Plate2_Hand"), Eyes("Plate2_Hand", 0.05f), Plate2At, Plate2At, 54f).Show("Plate2_Hand").Sound(H("Plate"), 0.9f).Sound(H("PlateOpen"), 0.6f, 1.2f),
            New(4f).See(Eyes("Boy_Hand"), Eyes("Boy_Hand", 0.02f), Spot("Boy_Hand", "RightHandMiddle1"), Spot("Boy_Hand", "RightHandMiddle1"), 58f).Show("Boy_Hand", "Boy_1987").Sound(H("Drill_Far"), 0.6f)
                .Say("", "emil", "Tomas! Hold your brother's hand!", 0.9f, 0f, -0.6f).Hold(0.8f),
            New(3.4f).Cut().See(Eyes("Boy_Hand"), Eyes("Boy_Hand"), Spot("Boy_Hand", "Head", 1), Spot("Boy_Hand", "Head", 1) + Vector3.up * 0.02f, 56f).Show("Boy_Hand", "Boy_1987")
                .Say("", "boytom", "I've got him, Dad.", 0.6f).Hold(1.2f),
            New(4.6f).Cut().See(D(15.9f, 1f, 17.2f), D(16f, 1f, 17.2f), D(17.6f, 1.02f, 17.9f), D(17.65f, 1.02f, 17.9f), 46f).Show("Boy_Gone", "Boy_1987")
                .Say("", "boytom", "Wow. Dad! Dad, look at the drill!", 0.9f).Hold(1.2f),
            New(9f).See(D(15.9f, 1f, 18.6f), D(19.4f, 1f, 18f), D(20f, 1.2f, 17.6f), D(21.9f, 1.4f, 17.5f), 60f).Show("Boy_1987", "Boy_Wall").Sound(Hum("child"), 0.7f).Hold(7f),
            New(6f).Cut().See(D(19.4f, 1f, 18f), D(20.1f, 1.02f, 17.8f), D(21.9f, 1.4f, 17.5f), D(21.9f, 1.4f, 17.5f), 58f).Show("Boy_1987", "Boy_Wall")
                .Say("", "many", "What is your name?", 0.4f).Ask("Tell it your name"),
            New(5f).Cut().See(Eyes("Boy_OwnHand", -0.05f), Eyes("Boy_OwnHand"), D(21.6f, 1f, 17.5f), D(21.6f, 1.02f, 17.5f), 62f).Show("Boy_1987", "Boy_Wall", "Boy_OwnHand")
                .Say("", "boy", "Danny.", 0.6f).Say("", "many", "Danny.", 0.4f, 1.2f).Hold(2.4f));

        // ============================================================================ 11

        internal static Shot[] Krall() => Film(
            New(6f).See(D(15f, 1.6f, -14.7f), D(15f, 1.6f, -14.9f), D(15f, 1.8f, -11f), D(15f, 1.9f, -12f), 58f).Show("Cage_KrallComes").Sound(H("Keys_1"), 0.9f)
                .Dan("No. No, no. There's nowhere left.", 1.1f).Say("", "krall", "Fourteen. Fifteen. Sixteen.", 0.6f).Hold(0.5f),
            New(9f).Cut().See(D(15f, 1.6f, -14.9f), D(15f, 1.6f, -14.9f), D(15f, 2.2f, -13f), D(15f, 2.2f, -13f), 50f).Show("Cage_KrallStands")
                .Say("", "ilse", "Fourteen. Twelve. Nine.", 0.6f, 0.2f, 0.5f).Say("", "krall", "Sixteen. No. Twelve... Which one was I on?", 0.5f, 0.6f)
                .Say("", "ilse", "Three. Seventeen. One.", 0.6f, 0.4f, 0.5f).Say("", "krall", "There was a door. I was holding a door. I can't... which door was I holding?", 0.7f, 0.8f).Hold(1.6f),
            New(6f).See(D(15f, 1.55f, -14.7f), D(15f, 1.5f, -14.6f), D(15f, 1.1f, -13.9f), D(15f, 1.1f, -13.9f), 40f).Show("Cage_KrallStands", "Cage_Key").Sound(H("KeyOut"), 1f)
                .Wait(2.2f).Say("", "krall", "Bed's made. If you want it.", 0.4f).Hold(2f),
            New(5f).See(D(15f, 1.6f, -14.9f), D(15f, 1.6f, -14.9f), D(15f, 1.9f, -12f), D(15f, 1.9f, -9f), 50f).Show("Cage_KrallGoes").Sound(H("Keys_1"), 0.5f).Say("", "ilse", "Go. Go, little one.", 0.5f, 0f, 0.5f).Hold(2f));

        // ============================================================================ 12, 13

        internal static readonly Vector3 TomAt = new Vector3(193.2f, 0f, 21.62f);
        private static Vector3 T(float x, float y, float z) => TomAt + new Vector3(x, y, z);

        internal static Shot[] Tom() => Film(
            New(7f).See(T(1.9f, 1.62f, -3.9f), T(1.3f, 1.6f, -2.4f), T(0f, 0.7f, 0f), T(0f, 0.7f, 0f), 50f).Sound(S("Doors/Slide"), 0.7f, -0.4f)
                .Wait(1.4f).Dan("Tom? Tom...", 1f).Hold(2.4f),
            New(6f).See(T(0.9f, 1.1f, -1.3f), T(0.85f, 1.15f, -1.25f), T(0.42f, 1.05f, 0.15f), T(0.42f, 1.1f, 0.2f), 40f).Dan("You're cold. You've been here for days. Oh, Tom. You've been here the whole time.", 1f).Hold(1.4f),
            New(8f).Cut().See(T(0.4f, 1f, -1.1f), T(0.35f, 0.95f, -1f), T(0.1f, 0.5f, -0.35f), T(0.1f, 0.5f, -0.35f), 40f).Dan("Danny, it's Tom.", 0.8f).Say("", "letter", Letter1, 0.5f, 0f),
            New(6f).Page("Don't come down.\nI got you out once already.\nYou won't remember.\nYou were humming the whole way up.").Say("", "letter", Letter2, 0.5f),
            New(6f).Page("If you hear me calling, it isn't me.\nIt only has the words we gave it, and I'm saying these\nout loud because it's quiet down here and I'm scared.").Say("", "letter", Letter3, 0.5f),
            New(6f).Page("So listen. The only way out is up.\nDown is what it wants.\nPlease. Don't come back to me.").Say("", "letter", Letter4, 0.5f),
            New(6f).Page("I let go of your hand once.\nI didn't this time.\nGo home, Danny.").Say("", "letter", Letter5, 0.5f).Hold(3f),
            // The letter is over. The voice isn't.
            New(9f).See(T(1.2f, 1.5f, -1.9f), T(1.15f, 1.5f, -1.8f), T(0.42f, 1.1f, 0.2f), T(0.42f, 1.15f, 0.2f), 40f)
                .Tom("Danny.|The door|is locked.|I can't get out.|Your hand.|Please.|I'm scared.|Come back to me.").Hold(2.2f));

        internal static Shot[] Plate3() => Film(
            New(5f).See(Eyes("Plate3_Hand", -0.05f), Eyes("Plate3_Hand"), T(0.43f, 1.1f, 0.05f), T(0.43f, 1.1f, 0.05f), 56f).Show("Plate3_Hand").Sound(H("Plate"), 1f)
                .Dan("I'm sorry, Tom. I'm so sorry.", 0.9f).Hold(1f),
            New(4f).Cut().See(Eyes("Plate3_Hand"), Eyes("Plate3_Hand", 0.05f), T(0.43f, 1.1f, 0.05f), T(0.43f, 1.1f, 0.05f), 48f).Show("Plate3_Hand").Silence(),
            New(6f).Cut().See(At(6, 7.4f, 1.6f, 19.4f), At(6, 7f, 1.7f, 19f), At(6, 0f, 2.6f, 13f), At(6, 0f, 3.2f, 13f), 58f).Shake(0.006f).Sound(H("PlateOpen"), 1f, -0.5f).Sound(H("CoreWake"), 1f, 0.6f)
                .Wait(1.6f).Say("", "many", "Danny.", 0.4f).Hold(2.6f));

        // ============================================================================ 14, 15

        internal static Shot[] Dawn() => Film(
            New(5f).See(F(-18.3f, 0.32f, 3.6f), F(-18.3f, 0.34f, 3.62f), F(-18.12f, 0.6f, 4.05f), F(-18.1f, 0.62f, 4.05f), 60f).Show("Dawn", "Waking_Hand").Roll(14f).Hold(4f),
            New(9f).See(F(-15.8f, 1.5f, 3.9f), F(-16.2f, 1.25f, 3.9f), F(-18.1f, 0.5f, 4.1f), F(-18.1f, 0.45f, 4f), 50f).Show("Dawn", "Dawn_Dan", "Dawn_Medic")
                .Say("MEDIC", "medic", "We've got a live one! Sir? Sir, can you hear me? You're all right. You're out.", 0.8f)
                .Say("MEDIC", "medic", "Was there anyone with you down there?", 0.6f, 1.2f).Hold(3.4f),
            New(7f).Cut().See(F(-17.75f, 0.75f, 3.2f), F(-17.85f, 0.68f, 3.25f), F(-18.25f, 0.22f, 3.4f), F(-18.25f, 0.22f, 3.4f), 26f).Show("Dawn", "Dawn_Dan")
                .Wait(1.6f).Say("", "tomclear", "Where's my brother?", 0.4f).Hold(3f));

        internal static Shot[] SecondTape() => Film(
            New(6f).Counter(0, 22).Sound(H("TapeHiss"), 0.4f).Wait(1f)
                .Say("", "interviewer", "Interview with the survivor of Harrow, Daniel Varga. First session. Mister Varga, can you tell me what happened?", 0.4f).Hold(2.5f),
            New(5f).Cut().Counter(23, 60).Sound(H("TapeHiss"), 0.4f).Say("", "interviewer", "Can you tell me your name, at least?", 0.4f).Hold(3.5f),
            New(3.2f).Cut().Counter(61, 3590).Sound(H("TapeSpool"), 0.8f, -0.5f),
            New(9f).Cut().Counter(3592, 3625).Sound(H("TapeHiss"), 0.4f, -0.5f)
                .Say("", "interviewer", "An hour. All right. It's late, and we're both tired.", 0.4f)
                .Say("", "interviewer", "I'm sorry. I never introduced myself. My name is Claire.", 0.4f, 1.6f).Wait(1.8f).Sound(Hum("dan"), 0.9f).Hold(9f));

        // ============================================================================ the other two endings

        /// <summary>He can't open it, and he can't go home: it would only call the next one.</summary>
        internal static Shot[] BedSeventeen() => Film(
            New(5f).Dan("I can't open it, Tom. And I can't go home. If I go, it only calls somebody else.", 0.7f)
                .Dan("There's one place it can't use me.", 0.6f, 0.9f).Hold(1f),
            New(7f).See(W(-9f, 1.6f, 31.6f), W(-9.6f, 1.6f, 31.9f), W(-11.3f, 0.6f, 33f), W(-11.3f, 0.6f, 33f), 52f).Show("Bed_Tucked").Sound(H("CellDoor"), 0.5f).Hold(5f),
            New(9f).See(W(-11.32f, 0.98f, 33.75f), W(-11.3f, 1f, 33.72f), W(-10.1f, 1.7f, 31.4f), W(-10.1f, 1.8f, 31.4f), 56f).Roll(-10f).Show("Bed_Tucked", "Bed_Krall").Sound(H("Keys_1"), 0.6f)
                .Say("", "krall", "Fifteen. Sixteen.", 0.4f).Say("", "krall", "Seventeen.", 0.4f, 1.6f).Hold(4.5f),
            New(5f).See(W(-11.32f, 0.98f, 33.75f), W(-11.32f, 0.98f, 33.75f), W(-10.1f, 1.7f, 31.4f), W(-11.2f, 2.9f, 32.6f), 56f).Roll(-10f).Show("Bed_Tucked").Say("", "ilse", "He's stopped counting.", 0.4f, 0f, 0.5f).Hold(2f),
            New(8f).See(F(20f, 3f, 40f), F(21f, 3.4f, 41f), F(30f, 3f, 47f), F(30f, 3f, 47f), 50f).Sound(H("Radio_Static"), 0.8f, 0.2f)
                .Say("ARMY RADIO", "army", "Harrow control, say again? Say again? All channels are... quiet. It's gone quiet.", 0.5f).Hold(3f));

        /// <summary>He never gave it a single word. It has nothing to call him with.</summary>
        internal static Shot[] NeverAnswer() => Film(
            New(6f).See(T(0.9f, 1.4f, -1.1f), T(0.85f, 1.38f, -1f), T(0.42f, 1.1f, 0.2f), T(0.42f, 1.1f, 0.2f), 40f).Hold(5f),
            New(6f).See(T(0.4f, 1f, -1.1f), T(1.4f, 1.5f, -2.6f), T(0f, 0.7f, 0f), T(0f, 0.7f, 0f), 46f).Dan("I'll look after the dog.", 0.6f).Hold(2.6f),
            New(6f).Sound(H("Ladder"), 0.8f, 0.2f).Hold(5f),
            New(9f).See(F(-1.5f, 1.5f, 74f), F(-1.4f, 1.6f, 71f), F(-1f, 1.9f, 60f), F(-1f, 2.6f, 50f), 58f).Show("Dawn").Sound(Hum("dan_short"), 0.9f, 1.5f).Hold(8f),
            New(5f).Hold(4f));
    }
}
